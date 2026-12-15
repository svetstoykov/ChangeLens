using System.Text.Json;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Handlers;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers.Support;
using ChangeLens.Engine.Protocol.Constants;
using ChangeLens.Engine.Protocol.Models;
using ChangeLens.Engine.Protocol.Services;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers;

/// <summary>Verifies the analysis-listChangedFiles protocol action mapping.</summary>
public sealed class AnalysisListChangedFilesHandlerTests
{
    private static readonly Guid RunId = Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab");

    /// <summary>Asynchronously verifies a request without parameters is rejected as invalid.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MissingParametersReturnsInvalidRequest()
    {
        var service = new StubRunFileAccessService();
        var handler = new AnalysisListChangedFilesHandler(service, new EngineProtocolSerializer());
        var request = new EngineProtocolRequest
        {
            ProtocolVersion = 1,
            RequestId = "list-1",
            Action = AnalysisActionConstants.ListChangedFilesAction,
        };

        var response = await handler.HandleAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Equal(0, service.ListCalls);
    }

    /// <summary>Asynchronously verifies a malformed run identifier maps to unknown run without calling the service.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MalformedRunIdReturnsUnknownRunWithoutCallingService()
    {
        var service = new StubRunFileAccessService();
        var handler = new AnalysisListChangedFilesHandler(service, new EngineProtocolSerializer());

        var response = await handler.HandleAsync(CreateRequest("""{"runId":"not-a-guid"}"""), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Equal(0, service.ListCalls);
    }

    /// <summary>Asynchronously verifies unknown properties are rejected by the strict parameter model.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnknownParameterPropertyReturnsInvalidRequest()
    {
        var handler = new AnalysisListChangedFilesHandler(new StubRunFileAccessService(), new EngineProtocolSerializer());

        var response = await handler.HandleAsync(
            CreateRequest($$"""{"runId":"{{RunId}}","extra":1}"""), TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies service failures keep their stable codes.</summary>
    /// <param name="code">The stable service error code.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(AnalysisErrorCode.UnknownRun)]
    [InlineData(AnalysisErrorCode.RunNotCompleted)]
    public async Task ServiceFailureIsForwardedWithItsCode(string code)
    {
        var handler = new AnalysisListChangedFilesHandler(
            new StubRunFileAccessService(list: _ => Task.FromResult<Result<IReadOnlyList<RunChangedFile>>>(
                OperationError.NotFound("failure", code))),
            new EngineProtocolSerializer());

        var response = await handler.HandleAsync(CreateRequest($$"""{"runId":"{{RunId}}"}"""), TestContext.Current.CancellationToken);

        Assert.Equal(code, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies every manifest category, withheld flag, and kind map to camelCase wire values.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ChangedFilesMapEveryCategoryWithheldFlagAndKind()
    {
        IReadOnlyList<RunChangedFile> files =
        [
            new("src/Widget.cs", null, SnapshotChangeCategory.Added, false, ChangedFileKind.Code),
            new("tests/Foo.Tests/FooTests.cs", null, SnapshotChangeCategory.Modified, false, ChangedFileKind.Test),
            new("src/bench/Sort.cs", null, SnapshotChangeCategory.Deleted, false, ChangedFileKind.Benchmark),
            new("new.cs", "old.cs", SnapshotChangeCategory.Renamed, false, ChangedFileKind.Code),
            new("t.cs", null, SnapshotChangeCategory.TypeChanged, false, ChangedFileKind.Code),
            new(".env", null, SnapshotChangeCategory.Added, true, ChangedFileKind.Code),
        ];
        var serializer = new EngineProtocolSerializer();
        var handler = new AnalysisListChangedFilesHandler(
            new StubRunFileAccessService(list: _ => Task.FromResult(Result.Success(files))), serializer);

        var response = await handler.HandleAsync(CreateRequest($$"""{"runId":"{{RunId}}"}"""), TestContext.Current.CancellationToken);

        var result = Assert.IsType<ProtocolResultResponse<AnalysisListChangedFilesResult>>(response).Result;
        Assert.Equal(["added", "modified", "deleted", "renamed", "typeChanged", "added"], result.Files.Select(file => file.Status));
        Assert.Equal("old.cs", result.Files[3].PreviousPath);
        Assert.Equal([false, false, false, false, false, true], result.Files.Select(file => file.Withheld));
        Assert.Equal(["code", "test", "benchmark", "code", "code", "code"], result.Files.Select(file => file.Kind));

        var wireJson = serializer.SerializeResponse(response);
        Assert.True(wireJson.IsSuccess);
        using var document = JsonDocument.Parse(wireJson.Data!);
        var wireKinds = document.RootElement
            .GetProperty("result")
            .GetProperty("files")
            .EnumerateArray()
            .Select(file => file.GetProperty("kind").GetString()!)
            .ToArray();
        Assert.Equal(["code", "test", "benchmark", "code", "code", "code"], wireKinds);
    }

    private static EngineProtocolRequest CreateRequest(string parametersJson) => new()
    {
        ProtocolVersion = EngineProtocolConstants.CurrentVersion,
        RequestId = "list-1",
        Action = AnalysisActionConstants.ListChangedFilesAction,
        Parameters = JsonDocument.Parse(parametersJson).RootElement.Clone(),
    };
}
