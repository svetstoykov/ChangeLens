using System.Globalization;
using System.Text.Json;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol;

/// <summary>
///     Verifies comparison actions through the real newline-delimited Engine process boundary.
/// </summary>
[Collection(typeof(EngineProcessCollection))]
public sealed class ComparisonProtocolTests
{
    /// <summary>
    ///     Verifies list, prepare, freshness, recoverable errors, and later valid work in one Engine process.
    /// </summary>
    [Fact]
    public async Task EngineProcessesComparisonJourneySequentially()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeReadyRepository(temporaryRoot);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "list-first",
                    "comparisons.listTargets",
                    new { path = repositoryPath }));
            using var list = await engine.ReadResponseAsync();
            AssertResultEnvelope(list.RootElement, "list-first");
            var page = list.RootElement.GetProperty("result");
            ProtocolResponseAssertions.AssertExactProperties(
                page,
                "targets",
                "suggestedTarget",
                "nextCursor",
                "targetSetToken",
                "unsupportedTargetCount");
            Assert.True(list.RootElement.GetRawText().Length < 64 * 1024);
            var targets = page.GetProperty("targets").EnumerateArray().ToArray();
            Assert.Contains(
                targets,
                target => target.GetProperty("kind").GetString() == "local" &&
                          target.GetProperty("fullName").GetString() == "refs/heads/topic");
            Assert.Contains(
                targets,
                target => target.GetProperty("kind").GetString() == "remoteTracking" &&
                          target.GetProperty("fullName").GetString() ==
                          "refs/remotes/origin/main");
            Assert.Equal(
                "refs/remotes/origin/main",
                page.GetProperty("suggestedTarget").GetProperty("fullName").GetString());

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "prepare-ready",
                    "comparisons.prepare",
                    new { path = repositoryPath, target = "refs/heads/topic" }));
            using var prepare = await engine.ReadResponseAsync();
            AssertResultEnvelope(prepare.RootElement, "prepare-ready");
            var prepared = prepare.RootElement.GetProperty("result");
            ProtocolResponseAssertions.AssertExactProperties(
                prepared,
                "repository",
                "target",
                "mergeBaseRevision",
                "currentWorkCommitCount",
                "targetOnlyCommitCount",
                "changedFileTotal",
                "uncommittedFileTotal",
                "stagedFileCount",
                "unstagedFileCount",
                "untrackedFileCount",
                "readiness",
                "freshnessToken");
            Assert.Equal("ready", prepared.GetProperty("readiness").GetProperty("state").GetString());
            Assert.Equal(1, prepared.GetProperty("currentWorkCommitCount").GetInt32());
            Assert.Equal(0, prepared.GetProperty("targetOnlyCommitCount").GetInt32());
            Assert.Equal(1, prepared.GetProperty("changedFileTotal").GetInt32());
            var freshnessToken = prepared.GetProperty("freshnessToken").GetString()!;

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "fresh-current",
                    "comparisons.checkFreshness",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/heads/topic",
                        freshnessToken,
                    }));
            using var freshness = await engine.ReadResponseAsync();
            AssertResultEnvelope(freshness.RootElement, "fresh-current");
            Assert.Equal(
                "current",
                freshness.RootElement.GetProperty("result").GetProperty("state").GetString());

            await engine.StandardInput.WriteLineAsync(
                """{"protocolVersion":1,"requestId":"malformed","action":"comparisons.prepare","parameters":{"path":"/repo"}}""");
            using var malformed = await engine.ReadResponseAsync();
            Assert.Equal("malformed", malformed.RootElement.GetProperty("requestId").GetString());
            Assert.Equal("protocol.invalidRequest", ProtocolResponseAssertions.FirstErrorCode(malformed));

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "recoverable",
                    "comparisons.checkFreshness",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/heads/topic",
                        freshnessToken = "invalid",
                    }));
            using var recoverable = await engine.ReadResponseAsync();
            Assert.Equal("comparison.invalidFreshnessToken", ProtocolResponseAssertions.FirstErrorCode(recoverable));

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "list-after-errors",
                    "comparisons.listTargets",
                    new { path = repositoryPath, query = "topic" }));
            engine.StandardInput.Close();
            using var final = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            AssertResultEnvelope(final.RootElement, "list-after-errors");
            Assert.Single(final.RootElement.GetProperty("result").GetProperty("targets").EnumerateArray());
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
    ///     Verifies a non-checked-out source prepares against its own tip and follows its revision for freshness.
    /// </summary>
    [Fact]
    public async Task EnginePreparesAndChecksFreshnessForNonCheckedOutSource()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "source repository");
            var baseRevision = ProtocolTestGit.Run(
                ["-C", repositoryPath, "rev-parse", "--verify", "HEAD"]).Trim();
            ProtocolTestGit.Run(["-C", repositoryPath, "branch", "feature"]);
            ProtocolTestGit.Run(["-C", repositoryPath, "checkout", "--quiet", "feature"]);
            File.WriteAllText(Path.Combine(repositoryPath, "feature.txt"), "feature\n");
            CommitAll(repositoryPath, "feature work");
            var featureRevision = ProtocolTestGit.Run(
                ["-C", repositoryPath, "rev-parse", "--verify", "HEAD"]).Trim();
            ProtocolTestGit.Run(["-C", repositoryPath, "checkout", "--quiet", "main"]);
            ProtocolTestGit.Run(
                ["-C", repositoryPath, "update-ref", "refs/remotes/origin/main", baseRevision]);
            File.WriteAllText(Path.Combine(repositoryPath, "untracked.txt"), "local work\n");
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "prepare-source",
                    "comparisons.prepare",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/remotes/origin/main",
                        source = "refs/heads/feature",
                    }));
            using var prepare = await engine.ReadResponseAsync();
            AssertResultEnvelope(prepare.RootElement, "prepare-source");
            var prepared = prepare.RootElement.GetProperty("result");
            Assert.Equal(baseRevision, prepared.GetProperty("mergeBaseRevision").GetString());
            Assert.Equal(1, prepared.GetProperty("currentWorkCommitCount").GetInt32());
            Assert.Equal(0, prepared.GetProperty("targetOnlyCommitCount").GetInt32());
            Assert.Equal(1, prepared.GetProperty("changedFileTotal").GetInt32());
            Assert.Equal(0, prepared.GetProperty("uncommittedFileTotal").GetInt32());
            Assert.Equal(0, prepared.GetProperty("stagedFileCount").GetInt32());
            Assert.Equal(0, prepared.GetProperty("unstagedFileCount").GetInt32());
            Assert.Equal(0, prepared.GetProperty("untrackedFileCount").GetInt32());
            var source = prepared.GetProperty("source");
            Assert.Equal("local", source.GetProperty("kind").GetString());
            Assert.Equal("feature", source.GetProperty("name").GetString());
            Assert.Equal("refs/heads/feature", source.GetProperty("fullName").GetString());
            Assert.Equal(featureRevision, source.GetProperty("revision").GetString());
            Assert.Equal(
                "main",
                prepared.GetProperty("repository").GetProperty("head").GetProperty("name").GetString());
            var freshnessToken = prepared.GetProperty("freshnessToken").GetString()!;

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "freshness-source-current",
                    "comparisons.checkFreshness",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/remotes/origin/main",
                        source = "refs/heads/feature",
                        freshnessToken,
                    }));
            using var current = await engine.ReadResponseAsync();
            Assert.Equal(
                "current",
                current.RootElement.GetProperty("result").GetProperty("state").GetString());

            ProtocolTestGit.Run(["-C", repositoryPath, "checkout", "--quiet", "feature"]);
            File.WriteAllText(Path.Combine(repositoryPath, "feature.txt"), "more feature\n");
            CommitAll(repositoryPath, "feature moves");
            ProtocolTestGit.Run(["-C", repositoryPath, "checkout", "--quiet", "main"]);
            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "freshness-source-stale",
                    "comparisons.checkFreshness",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/remotes/origin/main",
                        source = "refs/heads/feature",
                        freshnessToken,
                    }));
            using var stale = await engine.ReadResponseAsync();
            Assert.Equal(
                "stale",
                stale.RootElement.GetProperty("result").GetProperty("state").GetString());

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "prepare-source-invalid",
                    "comparisons.prepare",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/remotes/origin/main",
                        source = "feature",
                    }));
            using var invalid = await engine.ReadResponseAsync();
            Assert.Equal("comparison.targetInvalid", ProtocolResponseAssertions.FirstErrorCode(invalid));

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "prepare-source-missing",
                    "comparisons.prepare",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/remotes/origin/main",
                        source = "refs/heads/missing-source",
                    }));
            engine.StandardInput.Close();
            using var missing = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("comparison.targetUnavailable", ProtocolResponseAssertions.FirstErrorCode(missing));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies empty preparation and a later working-tree change map to the tagged freshness states.
    /// </summary>
    [Fact]
    public async Task EngineMapsEmptyAndStaleComparisonStates()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "empty repository");
            ProtocolTestGit.Run(["-C", repositoryPath, "branch", "same"]);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "prepare-empty",
                    "comparisons.prepare",
                    new { path = repositoryPath, target = "refs/heads/same" }));
            using var preparedResponse = await engine.ReadResponseAsync();
            var prepared = preparedResponse.RootElement.GetProperty("result");
            Assert.Equal("empty", prepared.GetProperty("readiness").GetProperty("state").GetString());
            Assert.Equal(0, prepared.GetProperty("changedFileTotal").GetInt32());
            var freshnessToken = prepared.GetProperty("freshnessToken").GetString()!;

            await File.WriteAllTextAsync(
                Path.Combine(repositoryPath, "untracked.txt"),
                "changed after preparation\n",
                TestContext.Current.CancellationToken);
            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "fresh-stale",
                    "comparisons.checkFreshness",
                    new
                    {
                        path = repositoryPath,
                        target = "refs/heads/same",
                        freshnessToken,
                    }));
            engine.StandardInput.Close();
            using var freshness = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal(
                "stale",
                freshness.RootElement.GetProperty("result").GetProperty("state").GetString());
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies an unresolved working-tree merge maps to the strict conflicts readiness variant.
    /// </summary>
    [Fact]
    public async Task EngineMapsConflictsReadiness()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "conflict repository");
            ProtocolTestGit.Run(["-C", repositoryPath, "branch", "conflict-target"]);
            ProtocolTestGit.Run(["-C", repositoryPath, "checkout", "--quiet", "conflict-target"]);
            await File.WriteAllTextAsync(
                Path.Combine(repositoryPath, "fixture.txt"),
                "target\n",
                TestContext.Current.CancellationToken);
            CommitAll(repositoryPath, "target change");
            ProtocolTestGit.Run(["-C", repositoryPath, "checkout", "--quiet", "main"]);
            await File.WriteAllTextAsync(
                Path.Combine(repositoryPath, "fixture.txt"),
                "current\n",
                TestContext.Current.CancellationToken);
            CommitAll(repositoryPath, "current change");
            ProtocolTestGit.Run(
                ["-C", repositoryPath, "merge", "--no-edit", "conflict-target"],
                expectedExitCode: 1);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "prepare-conflicts",
                    "comparisons.prepare",
                    new { path = repositoryPath, target = "refs/heads/conflict-target" }));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            var readiness = response.RootElement.GetProperty("result").GetProperty("readiness");
            ProtocolResponseAssertions.AssertExactProperties(readiness, "state", "conflictedFileCount");
            Assert.Equal("conflicts", readiness.GetProperty("state").GetString());
            Assert.Equal(1, readiness.GetProperty("conflictedFileCount").GetInt32());
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies comparison validation errors use their stable codes without terminating the Engine.
    /// </summary>
    [Fact]
    public async Task EngineReturnsStableComparisonValidationCodes()
    {
        var overlongQuery = new string('q', 257);
        await using var engine = ProtocolTestEngine.Start();
        var requests = new[]
        {
            CreateRequest(
                "invalid-query",
                "comparisons.listTargets",
                new { path = "/unused", query = overlongQuery }),
            CreateRequest(
                "invalid-page",
                "comparisons.listTargets",
                new { path = "/unused", after = "refs/heads/topic" }),
            CreateRequest(
                "invalid-target",
                "comparisons.prepare",
                new { path = "/unused", target = "topic" }),
            CreateRequest(
                "invalid-token",
                "comparisons.checkFreshness",
                new
                {
                    path = "/unused",
                    target = "refs/heads/topic",
                    freshnessToken = "short",
                }),
        };

        foreach (var request in requests)
        {
            await engine.StandardInput.WriteLineAsync(request);
        }

        engine.StandardInput.Close();
        var expectedCodes = new[]
        {
            "comparison.invalidTargetQuery",
            "comparison.invalidTargetPage",
            "comparison.targetInvalid",
            "comparison.invalidFreshnessToken",
        };

        foreach (var expectedCode in expectedCodes)
        {
            using var response = await engine.ReadResponseAsync();
            Assert.Equal(expectedCode, ProtocolResponseAssertions.FirstErrorCode(response));
        }

        await engine.WaitForExitAsync();
        Assert.Equal(0, engine.ExitCode);
    }

    /// <summary>
    ///     Verifies a continuation rejects a target set changed after the first page.
    /// </summary>
    [Fact]
    public async Task EngineReturnsTargetsChangedAfterRepositoryMutation()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeReadyRepository(temporaryRoot);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "targets-before-change",
                    "comparisons.listTargets",
                    new { path = repositoryPath }));
            using var firstPage = await engine.ReadResponseAsync();
            var result = firstPage.RootElement.GetProperty("result");
            var cursor = result.GetProperty("targets")[0].GetProperty("fullName").GetString()!;
            var token = result.GetProperty("targetSetToken").GetString()!;
            ProtocolTestGit.Run(["-C", repositoryPath, "branch", "added-after-page"]);

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "targets-after-change",
                    "comparisons.listTargets",
                    new
                    {
                        path = repositoryPath,
                        after = cursor,
                        targetSetToken = token,
                    }));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("comparison.targetsChanged", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies a target deleted after discovery maps to the stable unavailable error.
    /// </summary>
    [Fact]
    public async Task EngineReturnsTargetUnavailableWhenRefDisappearsAfterDiscovery()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "vanishing target repository");
            ProtocolTestGit.Run(["-C", repositoryPath, "branch", "vanishing"]);
            await using var engine = ProtocolTestEngine.Start(
                environment:
                    new Dictionary<string, string?>
                    {
                        ["ChangeLens__Repositories__GitExecutable"] = ProtocolTestGit.FixtureExecutablePath,
                        ["CHANGELENS_GIT_FIXTURE_MODE"] = "proxy-delete-target-after-check",
                        ["CHANGELENS_GIT_FIXTURE_REPOSITORY"] = repositoryPath,
                        ["CHANGELENS_GIT_FIXTURE_TARGET"] = "refs/heads/vanishing",
                    });

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "target-unavailable",
                    "comparisons.prepare",
                    new { path = repositoryPath, target = "refs/heads/vanishing" }));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("comparison.targetUnavailable", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies a target with an independent root maps to the stable unrelated-history error.
    /// </summary>
    [Fact]
    public async Task EngineReturnsUnrelatedHistoryForIndependentRoot()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "unrelated repository");
            var tree = ProtocolTestGit.Run(
                ["-C", repositoryPath, "rev-parse", "HEAD^{tree}"]).Trim();
            var unrelated = ProtocolTestGit.Run(
                ["-C", repositoryPath, "commit-tree", tree, "-m", "unrelated root"]).Trim();
            ProtocolTestGit.Run(
                ["-C", repositoryPath, "update-ref", "refs/heads/unrelated", unrelated]);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "unrelated-history",
                    "comparisons.prepare",
                    new { path = repositoryPath, target = "refs/heads/unrelated" }));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("comparison.unrelatedHistory", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies criss-cross histories with two best bases map to the stable ambiguous-base error.
    /// </summary>
    [Fact]
    public async Task EngineReturnsAmbiguousBaseForCrissCrossHistory()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "ambiguous repository");
            var root = ProtocolTestGit.Run(["-C", repositoryPath, "rev-parse", "HEAD"]).Trim();
            var tree = ProtocolTestGit.Run(
                ["-C", repositoryPath, "rev-parse", "HEAD^{tree}"]).Trim();
            var firstLeft = ProtocolTestGit.Run(
                ["-C", repositoryPath, "commit-tree", tree, "-p", root, "-m", "first left"]).Trim();
            var firstRight = ProtocolTestGit.Run(
                ["-C", repositoryPath, "commit-tree", tree, "-p", root, "-m", "first right"]).Trim();
            var current = ProtocolTestGit.Run(
                [
                    "-C",
                    repositoryPath,
                    "commit-tree",
                    tree,
                    "-p",
                    firstLeft,
                    "-p",
                    firstRight,
                    "-m",
                    "current merge",
                ]).Trim();
            var target = ProtocolTestGit.Run(
                [
                    "-C",
                    repositoryPath,
                    "commit-tree",
                    tree,
                    "-p",
                    firstRight,
                    "-p",
                    firstLeft,
                    "-m",
                    "target merge",
                ]).Trim();
            ProtocolTestGit.Run(["-C", repositoryPath, "update-ref", "refs/heads/main", current]);
            ProtocolTestGit.Run(["-C", repositoryPath, "update-ref", "refs/heads/ambiguous", target]);
            ProtocolTestGit.Run(["-C", repositoryPath, "reset", "--hard", "--quiet", "main"]);
            await using var engine = ProtocolTestEngine.Start();

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "ambiguous-base",
                    "comparisons.prepare",
                    new { path = repositoryPath, target = "refs/heads/ambiguous" }));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("comparison.ambiguousBase", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies a working-tree mutation during preparation maps to the stable conflict error.
    /// </summary>
    [Fact]
    public async Task EngineReturnsChangedDuringPreparationForMidActionMutation()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var repositoryPath = InitializeRepository(temporaryRoot, "changing repository");
            ProtocolTestGit.Run(["-C", repositoryPath, "branch", "same"]);
            var stateFile = Path.Combine(temporaryRoot, "status-count.txt");
            var mutationFile = Path.Combine(repositoryPath, "changed-during-preparation.txt");
            await using var engine = ProtocolTestEngine.Start(
                environment:
                    new Dictionary<string, string?>
                    {
                        ["ChangeLens__Repositories__GitExecutable"] = ProtocolTestGit.FixtureExecutablePath,
                        ["CHANGELENS_GIT_FIXTURE_MODE"] = "proxy-change-on-second-status",
                        ["CHANGELENS_GIT_FIXTURE_STATE_FILE"] = stateFile,
                        ["CHANGELENS_GIT_FIXTURE_MUTATION_FILE"] = mutationFile,
                    });

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "changed-during-preparation",
                    "comparisons.prepare",
                    new { path = repositoryPath, target = "refs/heads/same" }));
            engine.StandardInput.Close();
            using var response = await engine.ReadResponseAsync();
            await engine.WaitForExitAsync();

            Assert.Equal("comparison.changedDuringPreparation", ProtocolResponseAssertions.FirstErrorCode(response));
            Assert.True(File.Exists(mutationFile));
            Assert.Equal(0, engine.ExitCode);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    /// <summary>
    ///     Verifies bounded Git failures map to comparison-owned stable errors.
    /// </summary>
    /// <param name="fixtureMode">The controlled Git process behavior.</param>
    /// <param name="expectedCode">The expected stable comparison code.</param>
    [Theory]
    [InlineData("large-stdout", "comparison.tooLarge")]
    [InlineData("invalid-utf8", "comparison.inspectionFailed")]
    [InlineData("sleep", "comparison.timedOut")]
    public async Task EngineMapsBoundedGitFailuresToComparisonErrors(
        string fixtureMode,
        string expectedCode)
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();

        try
        {
            var selectedPath = Directory.CreateDirectory(
                Path.Combine(temporaryRoot, "selected")).FullName;
            await using var engine = ProtocolTestEngine.Start(
                environment:
                    new Dictionary<string, string?>
                    {
                        ["ChangeLens__Repositories__GitExecutable"] = ProtocolTestGit.FixtureExecutablePath,
                        ["CHANGELENS_GIT_FIXTURE_MODE"] = fixtureMode,
                    });

            await engine.StandardInput.WriteLineAsync(
                CreateRequest(
                    "bounded-failure",
                    "comparisons.listTargets",
                    new { path = selectedPath }));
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
    ///     Verifies comparison logs exclude caller parameters, transient context, and protocol payloads.
    /// </summary>
    [Fact]
    public async Task EngineLogsComparisonOutcomeWithoutSensitiveContextOrStdoutPollution()
    {
        var temporaryRoot = ProtocolTestGit.CreateTemporaryRoot();
        var logDirectory = Path.Combine(temporaryRoot, "logs");
        const string sensitivePath = "/sensitive/comparison/path";
        const string sensitiveQuery = "sensitive-query";
        const string sensitiveTarget = "refs/heads/sensitive-target";
        const string sensitiveToken = "sensitive-token";
        const string sensitiveContext = "private Change context";

        try
        {
            await using var engine = ProtocolTestEngine.Start(logDirectory, redirectStandardError: true);
            var listRequest = CreateRequest(
                "comparison-list-log-request",
                "comparisons.listTargets",
                new
                {
                    path = sensitivePath,
                    query = sensitiveQuery + new string('q', 257),
                });
            var freshnessRequest = CreateRequest(
                "comparison-log-request",
                "comparisons.checkFreshness",
                new
                {
                    path = sensitivePath,
                    target = sensitiveTarget,
                    freshnessToken = sensitiveToken,
                });

            await engine.StandardInput.WriteLineAsync(listRequest);
            await engine.StandardInput.WriteLineAsync(freshnessRequest);
            engine.StandardInput.Close();
            var listResponseLine = await engine.ReadResponseLineAsync();
            var freshnessResponseLine = await engine.ReadResponseLineAsync();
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
            AssertSafeComparisonLog(
                standardError,
                listRequest,
                listResponseLine,
                freshnessRequest,
                freshnessResponseLine,
                sensitivePath,
                sensitiveQuery,
                sensitiveTarget,
                sensitiveToken,
                sensitiveContext);
            AssertSafeComparisonLog(
                fileLog,
                listRequest,
                listResponseLine,
                freshnessRequest,
                freshnessResponseLine,
                sensitivePath,
                sensitiveQuery,
                sensitiveTarget,
                sensitiveToken,
                sensitiveContext);
        }
        finally
        {
            ProtocolTestGit.DeleteTemporaryRoot(temporaryRoot);
        }
    }

    private static string InitializeReadyRepository(string temporaryRoot)
    {
        var repositoryPath = InitializeRepository(temporaryRoot, "ready repository");
        ProtocolTestGit.Run(["-C", repositoryPath, "branch", "topic"]);
        ProtocolTestGit.Run(
            ["-C", repositoryPath, "update-ref", "refs/remotes/origin/main", "HEAD"]);
        ProtocolTestGit.Run(
            [
                "-C",
                repositoryPath,
                "symbolic-ref",
                "refs/remotes/origin/HEAD",
                "refs/remotes/origin/main",
            ]);
        ProtocolTestGit.Run(["-C", repositoryPath, "config", "branch.main.remote", "origin"]);
        ProtocolTestGit.Run(["-C", repositoryPath, "config", "branch.main.merge", "refs/heads/main"]);
        File.WriteAllText(Path.Combine(repositoryPath, "main.txt"), "current work\n");
        CommitAll(repositoryPath, "current work");
        return repositoryPath;
    }

    private static string InitializeRepository(string temporaryRoot, string directoryName)
    {
        var repositoryPath = Path.Combine(temporaryRoot, directoryName);
        ProtocolTestGit.Run(["init", "--initial-branch=main", repositoryPath]);
        ProtocolTestGit.Run(["-C", repositoryPath, "config", "user.name", "ChangeLens Test"]);
        ProtocolTestGit.Run(
            ["-C", repositoryPath, "config", "user.email", "changelens@example.invalid"]);
        ProtocolTestGit.Run(["-C", repositoryPath, "config", "commit.gpgSign", "false"]);
        var hooksPath = Directory.CreateDirectory(
            Path.Combine(repositoryPath, ".change-lens-empty-hooks")).FullName;
        ProtocolTestGit.Run(["-C", repositoryPath, "config", "core.hooksPath", hooksPath]);
        File.WriteAllText(Path.Combine(repositoryPath, "fixture.txt"), "baseline\n");
        CommitAll(repositoryPath, "initial fixture");
        return repositoryPath;
    }

    private static void CommitAll(string repositoryPath, string message)
    {
        ProtocolTestGit.Run(["-C", repositoryPath, "add", "--all"]);
        ProtocolTestGit.Run(
            [
                "-C",
                repositoryPath,
                "commit",
                "--quiet",
                "--no-gpg-sign",
                "-m",
                message,
            ]);
    }

    private static string CreateRequest(string requestId, string action, object parameters) =>
        JsonSerializer.Serialize(
            new
            {
                protocolVersion = 1,
                requestId,
                action,
                parameters,
            });

    private static void AssertResultEnvelope(JsonElement root, string requestId)
    {
        ProtocolResponseAssertions.AssertExactProperties(root, "protocolVersion", "type", "requestId", "result");
        Assert.Equal(1, root.GetProperty("protocolVersion").GetInt32());
        Assert.Equal("result", root.GetProperty("type").GetString());
        Assert.Equal(requestId, root.GetProperty("requestId").GetString());
    }

    /// <summary>
    ///     Asserts a captured log carries the correlation facts and none of the caller's sensitive values.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The selected path is checked against the operator-facing entries only, because <c>Debug</c>
    ///         deliberately records the Git command arguments and path-resolution exceptions that reproduce a
    ///         failing invocation. Every other value is checked against the whole log, at every level.
    ///     </para>
    /// </remarks>
    /// <param name="log">The captured log text.</param>
    /// <param name="listRequest">The target-listing request payload.</param>
    /// <param name="listResponse">The target-listing response payload.</param>
    /// <param name="freshnessRequest">The freshness-check request payload.</param>
    /// <param name="freshnessResponse">The freshness-check response payload.</param>
    /// <param name="sensitivePath">The selected repository path, permitted at <c>Debug</c> and below.</param>
    /// <param name="sensitiveValues">The values that must not appear at any level.</param>
    private static void AssertSafeComparisonLog(
        string log,
        string listRequest,
        string listResponse,
        string freshnessRequest,
        string freshnessResponse,
        string sensitivePath,
        params string[] sensitiveValues)
    {
        Assert.Contains("comparison-list-log-request", log, StringComparison.Ordinal);
        Assert.Contains("comparisons.listTargets", log, StringComparison.Ordinal);
        Assert.Contains("comparison.invalidTargetQuery", log, StringComparison.Ordinal);
        Assert.Contains("comparison-log-request", log, StringComparison.Ordinal);
        Assert.Contains("comparisons.checkFreshness", log, StringComparison.Ordinal);
        Assert.Contains("comparison.invalidFreshnessToken", log, StringComparison.Ordinal);
        Assert.DoesNotContain(listRequest, log, StringComparison.Ordinal);
        Assert.DoesNotContain(listResponse, log, StringComparison.Ordinal);
        Assert.DoesNotContain(freshnessRequest, log, StringComparison.Ordinal);
        Assert.DoesNotContain(freshnessResponse, log, StringComparison.Ordinal);
        Assert.DoesNotContain(sensitivePath, EngineLogEntries.InformationAndAbove(log), StringComparison.Ordinal);

        foreach (var value in sensitiveValues)
        {
            Assert.DoesNotContain(value, log, StringComparison.Ordinal);
        }
    }
}
