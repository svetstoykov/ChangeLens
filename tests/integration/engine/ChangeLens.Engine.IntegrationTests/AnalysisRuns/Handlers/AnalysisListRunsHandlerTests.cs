using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Models;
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

/// <summary>Verifies the analysis-listRuns protocol action mapping.</summary>
public sealed class AnalysisListRunsHandlerTests
{
    /// <summary>Asynchronously verifies a request without parameters is rejected as invalid.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MissingParametersReturnsInvalidRequest()
    {
        var coordinator = new StubAnalysisRunCoordinator();
        var handler = new AnalysisListRunsHandler(coordinator, new EngineProtocolSerializer());
        var request = new EngineProtocolRequest
        {
            ProtocolVersion = EngineProtocolConstants.CurrentVersion,
            RequestId = "analysis-history-1",
            Action = AnalysisActionConstants.ListRunsAction,
        };

        var response = await handler.HandleAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies unknown parameter properties are rejected by the strict parameter model.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnknownParameterPropertyReturnsInvalidRequest()
    {
        var coordinator = new StubAnalysisRunCoordinator();
        var handler = new AnalysisListRunsHandler(coordinator, new EngineProtocolSerializer());
        var request = CreateRequest(new { path = "/repo", extra = true });

        var response = await handler.HandleAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>
    ///     Asynchronously verifies every history entry maps its timestamps, state, refs, failure code, finding
    ///     counts, excluded total, and freshness.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task HistoryEntriesMapEveryProtocolField()
    {
        var completedRunId = Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab");
        var failedRunId = Guid.Parse("0298a1b2-3c4d-4e5f-9a9b-0123456789ac");
        var cancelledRunId = Guid.Parse("0398a1b2-3c4d-4e5f-aabb-0123456789ad");
        var interruptedRunId = Guid.Parse("0498a1b2-3c4d-4e5f-bbcc-0123456789ae");
        IReadOnlyList<AnalysisRunHistoryEntry> entries =
        [
            new AnalysisRunHistoryEntry(
                completedRunId,
                4_000,
                4_500,
                AnalysisRunState.Completed,
                "refs/remotes/origin/dev",
                "refs/heads/feature",
                null,
                new AnalysisRunFindingCounts(1, 2, 3),
                4,
                AnalysisRunFreshness.Current),
            new AnalysisRunHistoryEntry(
                failedRunId,
                3_000,
                3_400,
                AnalysisRunState.Failed,
                "refs/remotes/origin/dev",
                null,
                "analysis.captureFailed",
                null,
                0,
                AnalysisRunFreshness.Stale),
            new AnalysisRunHistoryEntry(
                cancelledRunId,
                2_000,
                2_300,
                AnalysisRunState.Cancelled,
                "refs/heads/main",
                null,
                null,
                null,
                1,
                AnalysisRunFreshness.Unknown),
            new AnalysisRunHistoryEntry(
                interruptedRunId,
                1_000,
                1_300,
                AnalysisRunState.Interrupted,
                "refs/heads/main",
                null,
                null,
                null,
                0,
                AnalysisRunFreshness.Stale),
        ];
        var handler = new AnalysisListRunsHandler(
            new StubAnalysisRunCoordinator(
                history: (_, _) => Task.FromResult(Result.Success(entries))),
            new StubEngineProtocolSerializer(new AnalysisListRunsParameters { Path = "/repo" }));

        var response = await handler.HandleAsync(CreateRequest(new { path = "/repo" }), TestContext.Current.CancellationToken);

        var result = Assert.IsType<AnalysisListRunsResult>(
            Assert.IsType<ProtocolResultResponse<AnalysisListRunsResult>>(response).Result);
        Assert.Collection(
            result.Runs,
            run =>
            {
                Assert.Equal(completedRunId.ToString(), run.RunId);
                Assert.Equal(4_000, run.RequestedAt);
                Assert.Equal(4_500, run.TerminalAt);
                Assert.Equal("completed", run.State);
                Assert.Equal("refs/remotes/origin/dev", run.Target);
                Assert.Equal("refs/heads/feature", run.Source);
                Assert.Null(run.FailureCode);
                Assert.Equal(new AnalysisFindingCountsResult(1, 2, 3), run.FindingCounts);
                Assert.Equal(4, run.ExcludedUncommittedTotal);
                Assert.Equal("current", run.Freshness);
            },
            run =>
            {
                Assert.Equal(failedRunId.ToString(), run.RunId);
                Assert.Equal("failed", run.State);
                Assert.Null(run.Source);
                Assert.Equal("analysis.captureFailed", run.FailureCode);
                Assert.Null(run.FindingCounts);
                Assert.Equal(0, run.ExcludedUncommittedTotal);
                Assert.Equal("stale", run.Freshness);
            },
            run =>
            {
                Assert.Equal(cancelledRunId.ToString(), run.RunId);
                Assert.Equal("cancelled", run.State);
                Assert.Null(run.FailureCode);
                Assert.Null(run.FindingCounts);
                Assert.Equal(1, run.ExcludedUncommittedTotal);
                Assert.Equal("unknown", run.Freshness);
            },
            run =>
            {
                Assert.Equal(interruptedRunId.ToString(), run.RunId);
                Assert.Equal("interrupted", run.State);
                Assert.Null(run.FindingCounts);
                Assert.Equal("stale", run.Freshness);
            });
    }

    /// <summary>
    ///     Asynchronously verifies the serialized response omits source, failure code, and finding counts when the
    ///     stored run does not carry them.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SerializedHistoryOmitsAbsentOptionalFields()
    {
        var runId = Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab");
        IReadOnlyList<AnalysisRunHistoryEntry> entries =
        [
            new AnalysisRunHistoryEntry(
                runId,
                1_000,
                2_000,
                AnalysisRunState.Cancelled,
                "refs/heads/main",
                null,
                null,
                null,
                0,
                AnalysisRunFreshness.Stale),
        ];
        var handler = new AnalysisListRunsHandler(
            new StubAnalysisRunCoordinator(history: (_, _) => Task.FromResult(Result.Success(entries))),
            new EngineProtocolSerializer());

        var response = await handler.HandleAsync(CreateRequest(new { path = "/repo" }), TestContext.Current.CancellationToken);
        var serialized = new EngineProtocolSerializer().SerializeResponse(response);

        Assert.True(serialized.IsSuccess);
        using var document = JsonDocument.Parse(serialized.Data!);
        var run = document.RootElement.GetProperty("result").GetProperty("runs")[0];
        Assert.False(run.TryGetProperty("source", out _));
        Assert.False(run.TryGetProperty("failureCode", out _));
        Assert.False(run.TryGetProperty("findingCounts", out _));
        Assert.Equal("stale", run.GetProperty("freshness").GetString());
        Assert.Equal(0, run.GetProperty("excludedUncommittedTotal").GetInt32());
    }

    /// <summary>Asynchronously verifies a repository resolution failure preserves its error code.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task RepositoryFailurePreservesItsErrorCode()
    {
        var handler = new AnalysisListRunsHandler(
            new StubAnalysisRunCoordinator(
                history: (_, _) => Task.FromResult<Result<IReadOnlyList<AnalysisRunHistoryEntry>>>(
                    OperationError.NotFound("Repository unavailable.", "analysis.repositoryUnavailable"))),
            new StubEngineProtocolSerializer(new AnalysisListRunsParameters { Path = "/repo" }));

        var response = await handler.HandleAsync(CreateRequest(new { path = "/repo" }), TestContext.Current.CancellationToken);

        Assert.Equal(
            "analysis.repositoryUnavailable",
            Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    private static EngineProtocolRequest CreateRequest(object parameters) => new()
    {
        ProtocolVersion = EngineProtocolConstants.CurrentVersion,
        RequestId = "analysis-history-1",
        Action = AnalysisActionConstants.ListRunsAction,
        Parameters = JsonSerializer.SerializeToElement(parameters),
    };
}
