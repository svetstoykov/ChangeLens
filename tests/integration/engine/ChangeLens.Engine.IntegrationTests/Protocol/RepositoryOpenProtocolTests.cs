using System.Globalization;
using System.Text.Json;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using ChangeLens.Infrastructure.Repositories.Services;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol;

/// <summary>
///     Verifies repository and local-state behavior through the real Engine process protocol.
/// </summary>
[Collection(typeof(EngineProcessCollection))]
public sealed class RepositoryOpenProtocolTests
{
    /// <summary>
    ///     Verifies repository history, preferred target, theme, restoration, and removal in one real Engine process.
    /// </summary>
    [Fact]
    public async Task EnginePersistsAndReconcilesPhaseOneLocalStateActions()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "durable repository");
            ProtocolTestGit.Run(["-C", repositoryPath, "branch", "baseline"]);
            File.WriteAllText(Path.Combine(repositoryPath, "current.txt"), "current work\n");
            ProtocolTestGit.Run(["-C", repositoryPath, "add", "--", "current.txt"]);
            ProtocolTestGit.Run(
                [
                    "-C",
                    repositoryPath,
                    "commit",
                    "--quiet",
                    "--no-gpg-sign",
                    "-m",
                    "current work",
                ]);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateOpenRequest("open", repositoryPath));
            using var openResponse = await engine.ReadResponseAsync();
            var repositoryId = openResponse.RootElement
                .GetProperty("result")
                .GetProperty("repositoryId")
                .GetString();
            Assert.False(string.IsNullOrWhiteSpace(repositoryId));

            await engine.StandardInput.WriteLineAsync(
                JsonSerializer.Serialize(
                    new
                    {
                        protocolVersion = 1,
                        requestId = "prepare",
                        action = "comparisons.prepare",
                        parameters = new
                        {
                            path = repositoryPath,
                            target = "refs/heads/baseline",
                        },
                    }));
            using var prepareResponse = await engine.ReadResponseAsync();
            Assert.Equal("result", prepareResponse.RootElement.GetProperty("type").GetString());

            await engine.StandardInput.WriteLineAsync(
                """{"protocolVersion":1,"requestId":"list","action":"repositories.listRecent"}""");
            using var listResponse = await engine.ReadResponseAsync();
            var listResult = listResponse.RootElement.GetProperty("result");
            Assert.Equal(repositoryId, listResult.GetProperty("lastRepositoryId").GetString());
            var recent = Assert.Single(listResult.GetProperty("repositories").EnumerateArray());
            Assert.Equal("refs/heads/baseline", recent.GetProperty("preferredTarget").GetString());

            await engine.StandardInput.WriteLineAsync(
                """{"protocolVersion":1,"requestId":"set-theme","action":"preferences.setColorTheme","parameters":{"colorTheme":"dark"}}""");
            using var setThemeResponse = await engine.ReadResponseAsync();
            Assert.Equal(JsonValueKind.Null, setThemeResponse.RootElement.GetProperty("result").ValueKind);

            await engine.StandardInput.WriteLineAsync(
                """{"protocolVersion":1,"requestId":"get-theme","action":"preferences.getColorTheme"}""");
            using var getThemeResponse = await engine.ReadResponseAsync();
            Assert.Equal(
                "dark",
                getThemeResponse.RootElement
                    .GetProperty("result")
                    .GetProperty("colorTheme")
                    .GetString());

            await engine.StandardInput.WriteLineAsync(
                """{"protocolVersion":1,"requestId":"restore","action":"repositories.restoreLast"}""");
            using var restoreResponse = await engine.ReadResponseAsync();
            var restoreResult = restoreResponse.RootElement.GetProperty("result");
            Assert.Equal("restored", restoreResult.GetProperty("state").GetString());
            Assert.Equal(repositoryId, restoreResult.GetProperty("repositoryId").GetString());

            await engine.StandardInput.WriteLineAsync(
                JsonSerializer.Serialize(
                    new
                    {
                        protocolVersion = 1,
                        requestId = "remove",
                        action = "repositories.removeRecent",
                        parameters = new { repositoryId },
                    }));
            using var removeResponse = await engine.ReadResponseAsync();
            Assert.Equal(JsonValueKind.Null, removeResponse.RootElement.GetProperty("result").ValueKind);

            await engine.StandardInput.WriteLineAsync(
                """{"protocolVersion":1,"requestId":"list-empty","action":"repositories.listRecent"}""");
            engine.StandardInput.Close();
            using var emptyListResponse = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();
            var emptyList = emptyListResponse.RootElement.GetProperty("result");
            Assert.Equal(JsonValueKind.Null, emptyList.GetProperty("lastRepositoryId").ValueKind);
            Assert.Empty(emptyList.GetProperty("repositories").EnumerateArray());
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies exact branch result values and JSON property names for a controlled repository.
    /// </summary>
    [Fact]
    public async Task EngineReturnsExactBranchRepositoryResult()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "branch repository");
            var revision = ProtocolTestGit.Run(["-C", repositoryPath, "rev-parse", "--verify", "HEAD"]).Trim();
            var canonicalPath = await ResolvePhysicalPathAsync(repositoryPath);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(CreateOpenRequest("branch-request", repositoryPath));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            AssertRepositoryEnvelope(response.RootElement, "branch-request");
            var repository = response.RootElement.GetProperty("result").GetProperty("repository");
            ProtocolResponseAssertions.AssertExactProperties(repository, "name", "canonicalPath", "head");
            Assert.Equal(new DirectoryInfo(canonicalPath).Name, repository.GetProperty("name").GetString());
            Assert.Equal(canonicalPath, repository.GetProperty("canonicalPath").GetString());
            var head = repository.GetProperty("head");
            ProtocolResponseAssertions.AssertExactProperties(head, "kind", "name", "revision");
            Assert.Equal("branch", head.GetProperty("kind").GetString());
            Assert.Equal("main", head.GetProperty("name").GetString());
            Assert.Equal(revision, head.GetProperty("revision").GetString());
            Assert.Equal(0, engine.ExitCode);
            Assert.Equal(
                string.Empty,
                await engine.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies exact detached result values and JSON property names for a controlled repository.
    /// </summary>
    [Fact]
    public async Task EngineReturnsExactDetachedRepositoryResult()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "detached repository");
            ProtocolTestGit.Run(["-C", repositoryPath, "checkout", "--detach", "--quiet", "HEAD"]);
            var revision = ProtocolTestGit.Run(["-C", repositoryPath, "rev-parse", "--verify", "HEAD"]).Trim();
            var canonicalPath = await ResolvePhysicalPathAsync(repositoryPath);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(CreateOpenRequest("detached-request", repositoryPath));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            AssertRepositoryEnvelope(response.RootElement, "detached-request");
            var repository = response.RootElement.GetProperty("result").GetProperty("repository");
            ProtocolResponseAssertions.AssertExactProperties(repository, "name", "canonicalPath", "head");
            Assert.Equal(new DirectoryInfo(canonicalPath).Name, repository.GetProperty("name").GetString());
            Assert.Equal(canonicalPath, repository.GetProperty("canonicalPath").GetString());
            var head = repository.GetProperty("head");
            ProtocolResponseAssertions.AssertExactProperties(head, "kind", "revision");
            Assert.Equal("detached", head.GetProperty("kind").GetString());
            Assert.Equal(revision, head.GetProperty("revision").GetString());
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies strict repository parameter rejection, including duplicate nested properties.
    /// </summary>
    [Fact]
    public async Task EngineRejectsMalformedRepositoryParameters()
    {
        var requests = new[]
        {
            """{"protocolVersion":1,"requestId":"missing","action":"repositories.open"}""",
            """{"protocolVersion":1,"requestId":"null","action":"repositories.open","parameters":null}""",
            """{"protocolVersion":1,"requestId":"array","action":"repositories.open","parameters":[]}""",
            """{"protocolVersion":1,"requestId":"scalar","action":"repositories.open","parameters":1}""",
            """{"protocolVersion":1,"requestId":"missing-path","action":"repositories.open","parameters":{}}""",
            """{"protocolVersion":1,"requestId":"wrong-type","action":"repositories.open","parameters":{"path":1}}""",
            """{"protocolVersion":1,"requestId":"wrong-case","action":"repositories.open","parameters":{"Path":"/repo"}}""",
            """{"protocolVersion":1,"requestId":"unknown","action":"repositories.open","parameters":{"path":"/repo","extra":true}}""",
            """{"protocolVersion":1,"requestId":"duplicate","action":"repositories.open","parameters":{"path":"/first","path":"/second"}}""",
        };
        await using var engine = ProtocolTestEngine.Start();

        foreach (var request in requests)
        {
            await engine.StandardInput.WriteLineAsync(request);
        }

        engine.StandardInput.Close();

        foreach (var request in requests)
        {
            using var response = await engine.ReadResponseAsync();
            Assert.Equal("protocol.invalidRequest", ProtocolResponseAssertions.FirstErrorCode(response));
        }

        await engine.WaitForExitAsync();
        Assert.Equal(0, engine.ExitCode);
        Assert.Equal(
            string.Empty,
            await engine.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Verifies stable repository errors for non-repository, bare, and unborn selections.
    /// </summary>
    /// <param name="repositoryState">The controlled repository state to create.</param>
    /// <param name="expectedCode">The expected stable repository error code.</param>
    [Theory]
    [InlineData("non-repository", "repository.notGitRepository")]
    [InlineData("bare", "repository.workTreeUnavailable")]
    [InlineData("unborn", "repository.headUnavailable")]
    public async Task EngineReturnsStableRepositoryStateError(
        string repositoryState,
        string expectedCode)
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var selectedPath = repositoryState switch
            {
                "non-repository" => Directory.CreateDirectory(
                    Path.Combine(temporaryRoot, "ordinary directory")).FullName,
                "bare" => InitializeRepository(
                    temporaryRoot,
                    "bare repository",
                    bare: true,
                    createCommit: false),
                "unborn" => InitializeRepository(
                    temporaryRoot,
                    "unborn repository",
                    bare: false,
                    createCommit: false),
                _ => throw new ArgumentOutOfRangeException(nameof(repositoryState)),
            };
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateOpenRequest("state-request", selectedPath));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal(expectedCode, ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies that a configured missing Git executable returns the stable availability error.
    /// </summary>
    [Fact]
    public async Task EngineReturnsStableMissingGitError()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var selectedPath = Directory.CreateDirectory(
                Path.Combine(temporaryRoot, "selected directory")).FullName;
            var missingExecutable = Path.Combine(temporaryRoot, "missing-git-executable");
            await using var engine = ProtocolTestEngine.Start(
                environment:
                    new Dictionary<string, string?>
                    {
                        ["ChangeLens__Repositories__GitExecutable"] = missingExecutable,
                    });

            await engine.StandardInput.WriteLineAsync(
                CreateOpenRequest("missing-git-request", selectedPath));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("git.unavailable", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies that a configured sleeping Git executable returns the stable timeout error.
    /// </summary>
    [Fact]
    public async Task EngineReturnsStableGitTimeoutError()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var selectedPath = Directory.CreateDirectory(
                Path.Combine(temporaryRoot, "selected directory")).FullName;
            await using var engine = ProtocolTestEngine.Start(
                environment:
                    new Dictionary<string, string?>
                    {
                        ["ChangeLens__Repositories__GitExecutable"] = ProtocolTestGit.FixtureExecutablePath,
                        ["CHANGELENS_GIT_FIXTURE_MODE"] = "sleep",
                    });

            await engine.StandardInput.WriteLineAsync(
                CreateOpenRequest("timeout-request", selectedPath));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync(TimeSpan.FromSeconds(25));
            await engine.WaitForExitAsync();

            Assert.Equal("git.timedOut", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies one Engine process handles status, repository open, and status sequentially.
    /// </summary>
    [Fact]
    public async Task EngineProcessesStatusOpenStatusSequentially()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "sequential repository");
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(CreateStatusRequest("status-before"));
            await engine.StandardInput.WriteLineAsync(CreateOpenRequest("open-middle", repositoryPath));
            await engine.StandardInput.WriteLineAsync(CreateStatusRequest("status-after"));
            engine.StandardInput.Close();

            using var first = await engine.ReadResponseAsync();
            using var second = await engine.ReadResponseAsync();
            using var third = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("status-before", first.RootElement.GetProperty("requestId").GetString());
            Assert.Equal(JsonValueKind.Null, first.RootElement.GetProperty("result").ValueKind);
            AssertRepositoryEnvelope(second.RootElement, "open-middle");
            Assert.Equal("status-after", third.RootElement.GetProperty("requestId").GetString());
            Assert.Equal(JsonValueKind.Null, third.RootElement.GetProperty("result").ValueKind);
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies a valid repository open succeeds after recoverable malformed input.
    /// </summary>
    [Fact]
    public async Task EngineProcessesValidOpenAfterMalformedRepositoryInput()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "recovery repository");
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                """{"protocolVersion":1,"requestId":"invalid-open","action":"repositories.open","parameters":{"path":1}}""");
            await engine.StandardInput.WriteLineAsync(
                CreateOpenRequest("valid-open", repositoryPath));
            engine.StandardInput.Close();

            using var first = await engine.ReadResponseAsync();
            using var second = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("protocol.invalidRequest", ProtocolResponseAssertions.FirstErrorCode(first));
            AssertRepositoryEnvelope(second.RootElement, "valid-open");
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Asynchronously verifies removal preserves schema detail and distinguishes a noncanonical repository identifier.
    /// </summary>
    /// <param name="request">The complete removal request.</param>
    /// <param name="requestId">The expected correlated request identifier.</param>
    /// <param name="expectedMessage">The expected validation detail.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(
        """{"protocolVersion":1,"requestId":"remove-malformed","action":"repositories.removeRecent","parameters":{"repositoryId":1}}""",
        "remove-malformed",
        "The parameters do not match the repositories.removeRecent schema.")]
    [InlineData(
        """
        {
          "protocolVersion": 1,
          "requestId": "remove-noncanonical",
          "action": "repositories.removeRecent",
          "parameters": {
            "repositoryId": "00000000-0000-0000-0000-00000000000A"
          }
        }
        """,
        "remove-noncanonical",
        "The repositories.removeRecent repositoryId must be a canonical GUID in 'D' format.")]
    public async Task EnginePreservesRemoveRecentValidationDetail(
        string request,
        string requestId,
        string expectedMessage)
    {
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(request.ReplaceLineEndings(string.Empty));
        engine.StandardInput.Close();
        using var response = await engine.ReadResponseAsync();
        await engine.WaitForExitAsync();

        AssertProtocolError(response, requestId, "Validation", "protocol.invalidRequest", expectedMessage);
        Assert.Equal(0, engine.ExitCode);
    }

    /// <summary>
    ///     Asynchronously verifies string-valued protocol enums reject both defined and unnamed numeric values.
    /// </summary>
    /// <param name="colorTheme">The numeric color-theme value to send.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(1)]
    [InlineData(123)]
    public async Task EngineRejectsNumericColorThemeValues(int colorTheme)
    {
        var requestId = $"numeric-theme-{colorTheme}";
        var request = JsonSerializer.Serialize(
            new
            {
                protocolVersion = 1,
                requestId,
                action = "preferences.setColorTheme",
                parameters = new { colorTheme },
            });
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(request);
        engine.StandardInput.Close();
        using var response = await engine.ReadResponseAsync();
        await engine.WaitForExitAsync();

        AssertProtocolError(
            response,
            requestId,
            "Validation",
            "protocol.invalidRequest",
            "The parameters do not match the preferences.setColorTheme schema.");
        Assert.Equal(0, engine.ExitCode);
    }

    /// <summary>
    ///     Verifies repository logs contain safe metadata while standard output contains only the response.
    /// </summary>
    [Fact]
    public async Task EngineLogsRepositoryOutcomeWithoutPathGitOutputOrStdoutPollution()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();
        var logDirectory = Path.Combine(temporaryRoot, "logs");

        try
        {
            var selectedPath = Directory.CreateDirectory(
                Path.Combine(temporaryRoot, "sensitive selected path")).FullName;
            await using var engine = ProtocolTestEngine.Start(
                logDirectory,
                redirectStandardError: true);
            var request = CreateOpenRequest("repository-log-request", selectedPath);

            await engine.StandardInput.WriteLineAsync(request);
            engine.StandardInput.Close();

            var responseLine = await engine.ReadResponseLineAsync();
            await engine.WaitForExitAsync();
            var remainingOutput = await engine.StandardOutput.ReadToEndAsync(
                TestContext.Current.CancellationToken);
            var standardError = await engine.StandardError.ReadToEndAsync(
                TestContext.Current.CancellationToken);
            var logFile = Assert.Single(Directory.GetFiles(logDirectory, "changelens-engine-*.log"));
            var fileLog = await File.ReadAllTextAsync(
                logFile,
                TestContext.Current.CancellationToken);

            Assert.Equal(string.Empty, remainingOutput);
            AssertSafeRepositoryLog(standardError, selectedPath, request, responseLine);
            AssertSafeRepositoryLog(fileLog, selectedPath, request, responseLine);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies a failed path resolution traces the failure without naming the path an operator can see.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task EngineLogsPathResolutionFailureWithoutTheSelectedPathAboveDebug()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();
        var logDirectory = Path.Combine(temporaryRoot, "logs");
        const string missingSegment = "sensitive missing path";

        try
        {
            await using var engine = ProtocolTestEngine.Start(logDirectory, redirectStandardError: true);
            var request = CreateOpenRequest(
                "repository-missing-path-request", Path.Combine(temporaryRoot, missingSegment));

            await engine.StandardInput.WriteLineAsync(request);
            engine.StandardInput.Close();

            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();
            var standardError = await engine.StandardError.ReadToEndAsync(
                TestContext.Current.CancellationToken);
            var logFile = Assert.Single(Directory.GetFiles(logDirectory, "changelens-engine-*.log"));
            var fileLog = await File.ReadAllTextAsync(
                logFile,
                TestContext.Current.CancellationToken);

            Assert.Equal("repository.pathNotFound", ProtocolResponseAssertions.FirstErrorCode(response));
            AssertSafeResolutionFailureLog(standardError, missingSegment);
            AssertSafeResolutionFailureLog(fileLog, missingSegment);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies an <see cref="IOException" /> during path resolution is traced at <c>Debug</c> without leaking
    ///     the path above <c>Debug</c>.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task EngineLogsIoPathResolutionFailureWithoutPathAboveDebug()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();
        var logDirectory = Path.Combine(temporaryRoot, "logs");
        const string sensitiveSegment = "sensitive-io-segment";

        try
        {
            var parentDirectory = Directory.CreateDirectory(Path.Combine(temporaryRoot, sensitiveSegment));
            var overlongPath = Path.Combine(parentDirectory.FullName, new string('a', 300));
            await using var engine = ProtocolTestEngine.Start(logDirectory, redirectStandardError: true);
            var request = CreateOpenRequest("repository-io-path-request", overlongPath);

            await engine.StandardInput.WriteLineAsync(request);
            engine.StandardInput.Close();

            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();
            var standardError = await engine.StandardError.ReadToEndAsync(
                TestContext.Current.CancellationToken);
            var logFile = Assert.Single(Directory.GetFiles(logDirectory, "changelens-engine-*.log"));
            var fileLog = await File.ReadAllTextAsync(
                logFile,
                TestContext.Current.CancellationToken);

            Assert.Equal("repository.inspectionFailed", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Contains(sensitiveSegment, standardError, StringComparison.Ordinal);
            Assert.Contains(sensitiveSegment, fileLog, StringComparison.Ordinal);
            Assert.DoesNotContain(sensitiveSegment, EngineLogEntries.InformationAndAbove(standardError), StringComparison.Ordinal);
            Assert.DoesNotContain(sensitiveSegment, EngineLogEntries.InformationAndAbove(fileLog), StringComparison.Ordinal);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    private static void AssertRepositoryEnvelope(JsonElement root, string requestId)
    {
        ProtocolResponseAssertions.AssertExactProperties(root, "protocolVersion", "type", "requestId", "result");
        Assert.Equal(1, root.GetProperty("protocolVersion").GetInt32());
        Assert.Equal("result", root.GetProperty("type").GetString());
        Assert.Equal(requestId, root.GetProperty("requestId").GetString());
        var result = root.GetProperty("result");
        ProtocolResponseAssertions.AssertExactProperties(result, "repositoryId", "repository", "preferredTarget");
        Assert.True(Guid.TryParseExact(result.GetProperty("repositoryId").GetString(), "D", out _));
        Assert.Equal(JsonValueKind.Null, result.GetProperty("preferredTarget").ValueKind);
    }

    private static void AssertSafeRepositoryLog(
        string log,
        string selectedPath,
        string request,
        string response)
    {
        Assert.Contains("repository-log-request", log, StringComparison.Ordinal);
        Assert.Contains("repositories.open", log, StringComparison.Ordinal);
        Assert.Contains("repository.notGitRepository", log, StringComparison.Ordinal);
        Assert.Contains(" in ", log, StringComparison.Ordinal);
        Assert.Contains(" ms.", log, StringComparison.Ordinal);
        Assert.DoesNotContain(selectedPath, EngineLogEntries.InformationAndAbove(log), StringComparison.Ordinal);
        Assert.DoesNotContain("fatal: not a git repository", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(request, log, StringComparison.Ordinal);
        Assert.DoesNotContain(response, log, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Asserts a path-resolution failure is diagnosable at <c>Debug</c> and unnamed above it.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <c>Debug</c> assertion also proves the failing branch ran. Without it the level assertion
    ///         would pass for a request that never reached path resolution at all.
    ///     </para>
    /// </remarks>
    /// <param name="log">The captured log text.</param>
    /// <param name="missingSegment">The distinctive directory name of the unresolvable path.</param>
    private static void AssertSafeResolutionFailureLog(string log, string missingSegment)
    {
        Assert.Contains("repository-missing-path-request", log, StringComparison.Ordinal);
        Assert.Contains("repository.pathNotFound", log, StringComparison.Ordinal);
        Assert.Contains(missingSegment, log, StringComparison.Ordinal);
        Assert.DoesNotContain(missingSegment, EngineLogEntries.InformationAndAbove(log), StringComparison.Ordinal);
    }

    private static void AssertProtocolError(
        JsonDocument response,
        string requestId,
        string expectedType,
        string expectedCode,
        string expectedMessage)
    {
        var root = response.RootElement;
        Assert.Equal("error", root.GetProperty("type").GetString());
        Assert.Equal(requestId, root.GetProperty("requestId").GetString());
        var error = Assert.Single(root.GetProperty("errors").EnumerateArray());
        Assert.Equal(expectedType, error.GetProperty("type").GetString());
        Assert.Equal(expectedCode, error.GetProperty("code").GetString());
        Assert.Equal(expectedMessage, error.GetProperty("message").GetString());
    }

    private static string CreateOpenRequest(string requestId, string path) =>
        JsonSerializer.Serialize(
            new
            {
                protocolVersion = 1,
                requestId,
                action = "repositories.open",
                parameters = new { path },
            });

    private static string CreateStatusRequest(string requestId) =>
        JsonSerializer.Serialize(
            new
            {
                protocolVersion = 1,
                requestId,
                action = "engine.checkStatus",
            });

    private static async Task<string> ResolvePhysicalPathAsync(string path)
    {
        var result = await new PhysicalRepositoryPathResolver().ResolveAsync(
            path,
            TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        return result.Data!;
    }

    private static string InitializeRepository(
        string temporaryRoot,
        string directoryName,
        bool bare = false,
        bool createCommit = true)
    {
        var repositoryPath = Path.Combine(temporaryRoot, directoryName);
        var arguments = new List<string> { "init" };
        if (bare)
        {
            arguments.Add("--bare");
        }
        else
        {
            arguments.Add("--initial-branch=main");
        }

        arguments.Add(repositoryPath);
        ProtocolTestGit.Run(arguments);

        if (bare)
        {
            return repositoryPath;
        }

        ProtocolTestGit.Run(["-C", repositoryPath, "config", "user.name", "ChangeLens Test"]);
        ProtocolTestGit.Run(
            ["-C", repositoryPath, "config", "user.email", "changelens@example.invalid"]);
        ProtocolTestGit.Run(["-C", repositoryPath, "config", "commit.gpgSign", "false"]);
        var hooksPath = Directory.CreateDirectory(
            Path.Combine(repositoryPath, ".change-lens-empty-hooks")).FullName;
        ProtocolTestGit.Run(["-C", repositoryPath, "config", "core.hooksPath", hooksPath]);

        if (createCommit)
        {
            const string fileName = "fixture.txt";
            File.WriteAllText(
                Path.Combine(repositoryPath, fileName),
                "repository protocol fixture\n");
            ProtocolTestGit.Run(["-C", repositoryPath, "add", "--", fileName]);
            ProtocolTestGit.Run(
                [
                    "-C",
                    repositoryPath,
                    "commit",
                    "--quiet",
                    "--no-gpg-sign",
                    "-m",
                    "initial fixture",
                ]);
        }

        return repositoryPath;
    }
}
