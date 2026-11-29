using System.Text.Json;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using ChangeLens.Engine.IntegrationTests.Support;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol;

/// <summary>
///     Verifies engine-status behavior through the real process protocol boundary.
/// </summary>
[Collection(typeof(EngineProcessCollection))]
public sealed class EngineStatusProtocolTests
{
    /// <summary>
    ///     Verifies that the real Engine result matches the shared cross-language fixture.
    /// </summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Fact]
    public async Task EngineStatusResultMatchesSharedFixture()
    {
        using var request = JsonDocument.Parse(
            await File.ReadAllTextAsync(
                FixturePath("engine-check-status.request.json"),
                TestContext.Current.CancellationToken));
        using var expected = JsonDocument.Parse(
            await File.ReadAllTextAsync(
                FixturePath("engine-check-status.result.json"),
                TestContext.Current.CancellationToken));
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(JsonSerializer.Serialize(request.RootElement));
        using var actual = await engine.ReadResponseAsync();

        Assert.True(JsonElement.DeepEquals(expected.RootElement, actual.RootElement));
    }

    /// <summary>
    ///     Verifies that the engine exits successfully when protocol input closes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Fact]
    public async Task EngineExitsSuccessfullyWhenStandardInputCloses()
    {
        await using var engine = ProtocolTestEngine.Start();

        engine.StandardInput.Close();

        await engine.WaitForExitAsync();
        Assert.Equal(0, engine.ExitCode);
    }

    /// <summary>
    ///     Verifies that the engine fails fast, without serving any protocol request, when local state cannot
    ///     initialize at startup.
    /// </summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Fact]
    public async Task EngineExitsWithFailureWhenLocalStateCannotInitialize()
    {
        var blockingFilePath = Path.Combine(
            Path.GetTempPath(),
            "ChangeLens.Engine.IntegrationTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.GetDirectoryName(blockingFilePath)!);
        await File.WriteAllTextAsync(blockingFilePath, string.Empty, TestContext.Current.CancellationToken);

        try
        {
            await using var engine = ProtocolTestEngine.Start(
                environment: new Dictionary<string, string?>
                {
                    ["ChangeLens__LocalState__Directory"] = blockingFilePath,
                });

            await engine.WaitForExitAsync();

            Assert.Equal(1, engine.ExitCode);
            Assert.Equal(
                string.Empty,
                await engine.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            File.Delete(blockingFilePath);
        }
    }

    /// <summary>
    ///     Verifies that logs contain safe metadata without persisting raw protocol payloads.
    /// </summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Fact]
    public async Task EngineLogsMetadataWithoutCorruptingStandardOutputOrPersistingRawPayloads()
    {
        const string request =
            "{\"protocolVersion\":2,\"requestId\":\"logging-request\",\"action\":\"engine.checkStatus\"}";
        var logDirectory = Path.Combine(
            Path.GetTempPath(),
            "ChangeLens.Engine.IntegrationTests",
            Guid.NewGuid().ToString("N"));

        try
        {
            await using var engine = ProtocolTestEngine.Start(logDirectory, redirectStandardError: true);

            await engine.StandardInput.WriteLineAsync(request);
            engine.StandardInput.Close();

            var responseLine = await engine.ReadResponseLineAsync();
            await engine.WaitForExitAsync();
            var remainingOutput = await engine.StandardOutput.ReadToEndAsync(
                TestContext.Current.CancellationToken);
            var standardError = await engine.StandardError.ReadToEndAsync(
                TestContext.Current.CancellationToken);
            var logFile = Assert.Single(Directory.GetFiles(logDirectory, "changelens-engine-*.log"));
            var fileLog = await File.ReadAllTextAsync(logFile, TestContext.Current.CancellationToken);

            Assert.Equal(string.Empty, remainingOutput);
            AssertLogContainsSafeOutcome(standardError, request, responseLine);
            AssertLogContainsSafeOutcome(fileLog, request, responseLine);
        }
        finally
        {
            if (Directory.Exists(logDirectory))
            {
                Directory.Delete(logDirectory, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Verifies that input rejected before its common envelope is accepted matches the shared uncorrelated-error fixture.
    /// </summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Fact]
    public async Task RejectedEnvelopeMatchesSharedUncorrelatedErrorFixture()
    {
        using var expected = JsonDocument.Parse(
            await File.ReadAllTextAsync(
                FixturePath("uncorrelated-error.response.json"),
                TestContext.Current.CancellationToken));
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(
            """{"protocolVersion":"1","requestId":"desktop-43","action":"engine.checkStatus"}""");
        using var actual = await engine.ReadResponseAsync();

        Assert.True(JsonElement.DeepEquals(expected.RootElement, actual.RootElement));
    }

    /// <summary>
    ///     Verifies exact structured errors for known protocol failures.
    /// </summary>
    /// <param name="request">The request that produces the known failure.</param>
    /// <param name="expectedType">The expected broad error category.</param>
    /// <param name="expectedCode">The expected stable error code.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("not-json", "MalformedInput", "protocol.invalidJson")]
    [InlineData("null", "Validation", "protocol.invalidRequest")]
    [InlineData("[]", "Validation", "protocol.invalidRequest")]
    [InlineData("{}", "Validation", "protocol.invalidRequest")]
    [InlineData(
        "{\"requestId\":\"id\",\"action\":\"engine.checkStatus\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"action\":\"engine.checkStatus\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"id\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"id\",\"action\":\"engine.checkStatus\"," +
        "\"requestId\":\"other\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"protocolVersion\":1,\"requestId\":\"id\"," +
        "\"action\":\"engine.checkStatus\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"id\",\"action\":\"engine.checkStatus\"," +
        "\"action\":\"engine.checkStatus\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"\",\"action\":\"engine.checkStatus\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"id\",\"action\":\"\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":\"1\",\"requestId\":\"id\",\"action\":\"engine.checkStatus\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":1,\"action\":\"engine.checkStatus\"}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"id\",\"action\":1}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"id\",\"action\":\"engine.checkStatus\"," +
        "\"extra\":true}",
        "Validation",
        "protocol.invalidRequest")]
    [InlineData(
        "{\"protocolVersion\":2,\"requestId\":\"id\",\"action\":\"engine.checkStatus\"}",
        "UnprocessableInput",
        "protocol.unsupportedVersion")]
    [InlineData(
        "{\"protocolVersion\":1,\"requestId\":\"id\",\"action\":\"unknown\"}",
        "NotFound",
        "protocol.unknownAction")]
    public async Task EngineReturnsStructuredErrorForKnownProtocolFailure(
        string request,
        string expectedType,
        string expectedCode)
    {
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(request);
        using var response = await engine.ReadResponseAsync();

        var root = response.RootElement;
        Assert.Equal(1, root.GetProperty("protocolVersion").GetInt32());
        Assert.Equal("error", root.GetProperty("type").GetString());
        var error = Assert.Single(root.GetProperty("errors").EnumerateArray());
        Assert.Equal(expectedType, error.GetProperty("type").GetString());
        Assert.Equal(expectedCode, error.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
    }

    /// <summary>
    ///     Verifies that status accepts and ignores supplied parameters.
    /// </summary>
    /// <param name="parametersJson">The explicitly supplied parameters value.</param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task EngineProcessesStatusWithIgnoredParameters(string parametersJson)
    {
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(
            $"{{\"protocolVersion\":1,\"requestId\":\"id\",\"action\":\"engine.checkStatus\",\"parameters\":{parametersJson}}}");
        using var response = await engine.ReadResponseAsync();

        var root = response.RootElement;
        Assert.Equal(1, root.GetProperty("protocolVersion").GetInt32());
        Assert.Equal("result", root.GetProperty("type").GetString());
        Assert.Equal("id", root.GetProperty("requestId").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("result").ValueKind);
    }

    /// <summary>
    ///     Verifies that malformed input is rejected before a following valid action completes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Fact]
    public async Task EngineProcessesValidActionAfterRejectedInput()
    {
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync("not-json");
        await engine.StandardInput.WriteLineAsync(
            """{"protocolVersion":1,"requestId":"request-valid","action":"engine.checkStatus"}""");
        engine.StandardInput.Close();

        using var first = await engine.ReadResponseAsync();
        using var second = await engine.ReadResponseAsync();
        await engine.WaitForExitAsync();

        Assert.Equal("protocol.invalidJson", ProtocolResponseAssertions.FirstErrorCode(first));
        Assert.Equal("request-valid", second.RootElement.GetProperty("requestId").GetString());
        Assert.Equal(JsonValueKind.Null, second.RootElement.GetProperty("result").ValueKind);
        Assert.Equal(0, engine.ExitCode);
    }

    /// <summary>
    ///     Verifies that one process handles multiple status actions sequentially.
    /// </summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Fact]
    public async Task EngineProcessesMultipleSequentialActions()
    {
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(
            """{"protocolVersion":1,"requestId":"request-1","action":"engine.checkStatus"}""");
        await engine.StandardInput.WriteLineAsync(
            """{"protocolVersion":1,"requestId":"request-2","action":"engine.checkStatus"}""");
        engine.StandardInput.Close();

        using var first = await engine.ReadResponseAsync();
        using var second = await engine.ReadResponseAsync();
        await engine.WaitForExitAsync();

        Assert.Equal("request-1", first.RootElement.GetProperty("requestId").GetString());
        Assert.Equal("request-2", second.RootElement.GetProperty("requestId").GetString());
        Assert.Equal(0, engine.ExitCode);
        Assert.Equal(
            string.Empty,
            await engine.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    private static void AssertLogContainsSafeOutcome(string log, string request, string response)
    {
        Assert.Contains("logging-request", log, StringComparison.Ordinal);
        Assert.Contains("engine.checkStatus", log, StringComparison.Ordinal);
        Assert.Contains("protocol.unsupportedVersion", log, StringComparison.Ordinal);
        Assert.Contains(" in ", log, StringComparison.Ordinal);
        Assert.Contains(" ms.", log, StringComparison.Ordinal);
        Assert.DoesNotContain(request, log, StringComparison.Ordinal);
        Assert.DoesNotContain(response, log, StringComparison.Ordinal);
    }

    private static string FixturePath(string fileName) =>
        Path.Combine(RepositoryPaths.EngineProtocolV1, "fixtures", fileName);
}
