using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Handlers;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers.Support;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using ChangeLens.Engine.Protocol.Constants;
using ChangeLens.Engine.Protocol.Models;
using ChangeLens.Engine.Protocol.Services;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers;

/// <summary>Verifies the analysis-deleteRun protocol action mapping.</summary>
public sealed class AnalysisDeleteRunHandlerTests
{
    private static readonly Guid RunId = Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab");

    /// <summary>Asynchronously verifies a successful deletion maps the fixed deleted state.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SuccessfulDeletionReturnsTheDeletedState()
    {
        Guid? deletedRunId = null;
        var handler = new AnalysisDeleteRunHandler(
            new StubAnalysisRunCoordinator(deleteRun: (runId, _) =>
            {
                deletedRunId = runId;
                return Task.FromResult(Result.Success());
            }),
            new StubEngineProtocolSerializer(new AnalysisDeleteRunParameters { RunId = RunId.ToString() }));

        var response = await handler.HandleAsync(CreateRequest(new { runId = RunId }), TestContext.Current.CancellationToken);

        var result = Assert.IsType<AnalysisDeleteRunResult>(
            Assert.IsType<ProtocolResultResponse<AnalysisDeleteRunResult>>(response).Result);
        Assert.Equal("deleted", result.State);
        Assert.Equal(RunId, deletedRunId);
    }

    /// <summary>Asynchronously verifies a malformed run identifier maps to unknown run without calling the coordinator.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MalformedRunIdReturnsUnknownRunWithoutCallingCoordinator()
    {
        var handler = new AnalysisDeleteRunHandler(
            new StubAnalysisRunCoordinator(),
            new StubEngineProtocolSerializer(new AnalysisDeleteRunParameters { RunId = "not-a-guid" }));

        var response = await handler.HandleAsync(CreateRequest(new { runId = "not-a-guid" }), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies an unknown run identifier preserves the not-found code.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnknownRunPreservesUnknownRunCode()
    {
        var handler = new AnalysisDeleteRunHandler(
            new StubAnalysisRunCoordinator(deleteRun: (_, _) => Task.FromResult(
                Result.Fail(OperationError.NotFound(
                    "No analysis run matches the supplied identifier.", AnalysisErrorCode.UnknownRun)))),
            new StubEngineProtocolSerializer(new AnalysisDeleteRunParameters { RunId = RunId.ToString() }));

        var response = await handler.HandleAsync(CreateRequest(new { runId = RunId }), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies an unfinished run preserves the not-finished code.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnfinishedRunPreservesRunNotFinishedCode()
    {
        var handler = new AnalysisDeleteRunHandler(
            new StubAnalysisRunCoordinator(deleteRun: (_, _) => Task.FromResult(
                Result.Fail(OperationError.Conflict(
                    "The analysis run has not finished.", AnalysisErrorCode.RunNotFinished)))),
            new StubEngineProtocolSerializer(new AnalysisDeleteRunParameters { RunId = RunId.ToString() }));

        var response = await handler.HandleAsync(CreateRequest(new { runId = RunId }), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.RunNotFinished, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies a request without parameters is rejected as invalid.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MissingParametersReturnsInvalidRequest()
    {
        var handler = new AnalysisDeleteRunHandler(new StubAnalysisRunCoordinator(), new EngineProtocolSerializer());
        var request = new EngineProtocolRequest
        {
            ProtocolVersion = EngineProtocolConstants.CurrentVersion,
            RequestId = "analysis-delete-1",
            Action = AnalysisActionConstants.DeleteRunAction,
        };

        var response = await handler.HandleAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies unknown parameter properties are rejected by the strict parameter model.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnknownParameterPropertyReturnsInvalidRequest()
    {
        var handler = new AnalysisDeleteRunHandler(new StubAnalysisRunCoordinator(), new EngineProtocolSerializer());

        var response = await handler.HandleAsync(
            CreateRequest(new { runId = RunId, extra = true }),
            TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    private static EngineProtocolRequest CreateRequest(object parameters) => new()
    {
        ProtocolVersion = EngineProtocolConstants.CurrentVersion,
        RequestId = "analysis-delete-1",
        Action = AnalysisActionConstants.DeleteRunAction,
        Parameters = JsonSerializer.SerializeToElement(parameters),
    };
}
