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
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers;

/// <summary>Verifies the analysis-getLast protocol action mapping.</summary>
public sealed class AnalysisGetLastHandlerTests
{
    [Fact]
    public async Task NoCompletedRunMapsToNone()
    {
        var handler = new AnalysisGetLastHandler(
            new StubAnalysisRunCoordinator(getLastCompleted: (_, _) => Task.FromResult(Result.Success<AnalysisRunReference?>(null))),
            new StubEngineProtocolSerializer(new AnalysisGetLastParameters { Path = "/repo" }));

        var response = await handler.HandleAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.IsType<NoneAnalysisGetLastResult>(Assert.IsType<ProtocolResultResponse<AnalysisGetLastResult>>(response).Result);
    }

    [Fact]
    public async Task CompletedRunMapsItsReference()
    {
        var reference = new AnalysisRunReference(
            Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab"),
            "refs/remotes/origin/dev",
            1720000000500);
        var handler = new AnalysisGetLastHandler(
            new StubAnalysisRunCoordinator(getLastCompleted: (_, _) => Task.FromResult<Result<AnalysisRunReference?>>(reference)),
            new StubEngineProtocolSerializer(new AnalysisGetLastParameters { Path = "/repo" }));

        var response = await handler.HandleAsync(CreateRequest(), TestContext.Current.CancellationToken);

        var actual = Assert.IsType<FoundAnalysisGetLastResult>(
            Assert.IsType<ProtocolResultResponse<AnalysisGetLastResult>>(response).Result).Run;
        Assert.Equal("0198a1b2-3c4d-4e5f-8a9b-0123456789ab", actual.RunId);
        Assert.Equal("refs/remotes/origin/dev", actual.Target);
        Assert.Equal(1720000000500, actual.CompletedAt);
    }

    [Fact]
    public async Task RepositoryFailurePreservesItsErrorCode()
    {
        var handler = new AnalysisGetLastHandler(
            new StubAnalysisRunCoordinator(getLastCompleted: (_, _) => Task.FromResult<Result<AnalysisRunReference?>>(
                OperationError.NotFound("Repository unavailable.", "analysis.repositoryUnavailable"))),
            new StubEngineProtocolSerializer(new AnalysisGetLastParameters { Path = "/repo" }));

        var response = await handler.HandleAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.Equal("analysis.repositoryUnavailable", Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    private static EngineProtocolRequest CreateRequest() => new()
    {
        ProtocolVersion = EngineProtocolConstants.CurrentVersion,
        RequestId = "analysis-last-test",
        Action = AnalysisActionConstants.GetLastAction,
        Parameters = JsonSerializer.SerializeToElement(new { path = "/repo" }),
    };
}
