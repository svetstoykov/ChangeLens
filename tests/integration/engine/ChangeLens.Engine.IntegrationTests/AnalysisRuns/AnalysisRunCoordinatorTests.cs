using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.Repositories.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Services;
using ChangeLens.Engine.Hosting.Models;
using ChangeLens.Engine.IntegrationTests.AnalysisRuns.Support;
using ChangeLens.Engine.IntegrationTests.Comparisons.Handlers.Support;
using ChangeLens.Infrastructure.Repositories.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns;

/// <summary>Verifies analysis-run coordination across freshness, durable state, and processor control.</summary>
public sealed class AnalysisRunCoordinatorTests
{
    [Fact]
    public async Task StartWithStaleFreshnessReturnsRejectedStaleWithoutPersistence()
    {
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(),
            new AnalysisProcessorControl(),
            new ComparisonFreshnessCheck(ComparisonFreshnessState.Stale, null, null));

        var outcome = await coordinator.StartAsync(
            "/repository",
            "refs/heads/main",
            null,
            new string('0', 64),
            null,
            null,
            TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisStartOutcomeKind.RejectedStale, outcome.Data!.Kind);
    }

    [Fact]
    public async Task AcceptedStartSignalsProcessor()
    {
        var processor = new AnalysisProcessorControl();
        var waitForSignal = processor.WaitForPendingWorkAsync(TestContext.Current.CancellationToken);
        var store = new StubAnalysisRunStore(create: (_, _) => Task.FromResult<Result<AnalysisStartOutcome>>(
            new AnalysisStartOutcome(
                AnalysisStartOutcomeKind.Accepted,
                Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab"),
                42,
                null)));
        var coordinator = CreateCoordinator(store, processor, CreateCurrentFreshness());

        var outcome = await coordinator.StartAsync(
            "/repository",
            "refs/heads/main",
            null,
            new string('0', 64),
            null,
            null,
            TestContext.Current.CancellationToken);

        await waitForSignal;
        Assert.Equal(AnalysisStartOutcomeKind.Accepted, outcome.Data!.Kind);
    }

    [Fact]
    public async Task SourceStartAcceptsTheResolvedSourceRevisionAndReference()
    {
        AnalysisRunAcceptance? accepted = null;
        var processor = new AnalysisProcessorControl();
        var store = new StubAnalysisRunStore(create: (acceptance, _) =>
        {
            accepted = acceptance;
            return Task.FromResult<Result<AnalysisStartOutcome>>(
                new AnalysisStartOutcome(
                    AnalysisStartOutcomeKind.Accepted,
                    Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab"),
                    42,
                    null));
        });
        var freshness = new ComparisonFreshnessCheck(
            ComparisonFreshnessState.Current,
            new RepositoryDescriptor(
                "change_lens",
                "/repository",
                new BranchRepositoryHead("main", "0123456789abcdef0123456789abcdef01234567")),
            "89abcdef0123456789abcdef0123456789abcdef",
            "11223344556677889900aabbccddeeff00112233");
        var coordinator = CreateCoordinator(store, processor, freshness);

        var outcome = await coordinator.StartAsync(
            "/repository",
            "refs/remotes/origin/main",
            "refs/heads/feature",
            new string('0', 64),
            null,
            null,
            TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisStartOutcomeKind.Accepted, outcome.Data!.Kind);
        Assert.NotNull(accepted);
        Assert.Equal("11223344556677889900aabbccddeeff00112233", accepted.HeadRevision);
        Assert.Equal("refs/heads/feature", accepted.SourceReference);
        Assert.Equal("refs/remotes/origin/main", accepted.Target);
    }

    [Fact]
    public async Task HeadStartAcceptsTheCheckedOutRevisionWithoutASourceReference()
    {
        AnalysisRunAcceptance? accepted = null;
        var processor = new AnalysisProcessorControl();
        var store = new StubAnalysisRunStore(create: (acceptance, _) =>
        {
            accepted = acceptance;
            return Task.FromResult<Result<AnalysisStartOutcome>>(
                new AnalysisStartOutcome(
                    AnalysisStartOutcomeKind.Accepted,
                    Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab"),
                    42,
                    null));
        });
        var coordinator = CreateCoordinator(store, processor, CreateCurrentFreshness());

        var outcome = await coordinator.StartAsync(
            "/repository",
            "refs/remotes/origin/main",
            null,
            new string('0', 64),
            null,
            null,
            TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisStartOutcomeKind.Accepted, outcome.Data!.Kind);
        Assert.NotNull(accepted);
        Assert.Equal("0123456789abcdef0123456789abcdef01234567", accepted.HeadRevision);
        Assert.Null(accepted.SourceReference);
    }

    [Fact]
    public async Task CancelUnknownRunReturnsUnknownRunError()
    {
        var store = new StubAnalysisRunStore(requestCancellation: (_, _, _) => Task.FromResult(
            Result.ErrorFromResult<AnalysisRunDetail>(Result.Fail(
                OperationError.NotFound("No analysis run matches the supplied identifier.", "analysis.unknownRun")))));
        var coordinator = CreateCoordinator(store, new AnalysisProcessorControl(), CreateCurrentFreshness());

        var result = await coordinator.CancelAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("analysis.unknownRun", result.Errors[0].Code);
    }

    [Fact]
    public async Task CancelInterruptsTheRunCurrentlyExecutingInThisProcess()
    {
        var processor = new AnalysisProcessorControl();
        var runId = Guid.NewGuid();
        var store = new StubAnalysisRunStore(requestCancellation: (_, _, _) => Task.FromResult<Result<AnalysisRunDetail>>(CreateDetail(runId)));
        var coordinator = CreateCoordinator(store, processor, CreateCurrentFreshness());
        var runToken = processor.BeginRun(runId);

        await coordinator.CancelAsync(runId, TestContext.Current.CancellationToken);

        Assert.True(runToken.IsCancellationRequested);
    }

    [Fact]
    public async Task CancelDoesNotInterruptARunThatIsNotExecuting()
    {
        var processor = new AnalysisProcessorControl();
        var executingRunId = Guid.NewGuid();
        var otherRunId = Guid.NewGuid();
        var store = new StubAnalysisRunStore(requestCancellation: (_, _, _) => Task.FromResult<Result<AnalysisRunDetail>>(CreateDetail(otherRunId)));
        var coordinator = CreateCoordinator(store, processor, CreateCurrentFreshness());
        var runToken = processor.BeginRun(executingRunId);

        await coordinator.CancelAsync(otherRunId, TestContext.Current.CancellationToken);

        Assert.False(runToken.IsCancellationRequested);
    }

    [Fact]
    public async Task HistoryComputesOneCurrentTokenPerComparisonPairAndMarksEachEntry()
    {
        var records = new List<AnalysisRunHistoryRecord>
        {
            CreateHistoryRecord(4_000, "refs/heads/main", null, "current-token"),
            CreateHistoryRecord(3_000, "refs/heads/main", null, "older-token"),
            CreateHistoryRecord(2_000, "refs/heads/main", "refs/heads/feature", "feature-token"),
            CreateHistoryRecord(1_000, "refs/heads/deleted", null, "deleted-token"),
        };
        var calls = new List<(string Target, string? Source)>();
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(getHistory: (_, _) => Task.FromResult(
                Result.Success<IReadOnlyList<AnalysisRunHistoryRecord>>(records))),
            new AnalysisProcessorControl(),
            CreateCurrentFreshness(),
            (_, target, source, _) =>
            {
                calls.Add((target!, source));
                return (target, source) switch
                {
                    ("refs/heads/main", null) => Task.FromResult(Result.Success<string>("current-token")),
                    ("refs/heads/main", "refs/heads/feature") => Task.FromResult(Result.Success<string>("feature-token")),
                    _ => Task.FromResult(Result.ErrorFromResult<string>(Result.Fail(
                        OperationError.NotFound("The comparison target is no longer available.",
                            "comparison.targetUnavailable")))),
                };
            });

        var result = await coordinator.GetHistoryAsync(Directory.GetCurrentDirectory(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Collection(
            result.Data!,
            entry => Assert.Equal(AnalysisRunFreshness.Current, entry.Freshness),
            entry => Assert.Equal(AnalysisRunFreshness.Stale, entry.Freshness),
            entry => Assert.Equal(AnalysisRunFreshness.Current, entry.Freshness),
            entry => Assert.Equal(AnalysisRunFreshness.Unknown, entry.Freshness));
        Assert.Equal(
            new[] { ("refs/heads/main", (string?)null), ("refs/heads/main", "refs/heads/feature"), ("refs/heads/deleted", (string?)null) },
            calls);
    }

    [Fact]
    public async Task HistoryStoreFailurePreservesItsErrorCode()
    {
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(getHistory: (_, _) => Task.FromResult(
                Result.ErrorFromResult<IReadOnlyList<AnalysisRunHistoryRecord>>(Result.Fail(
                    OperationError.NotFound("Repository unavailable.", "analysis.repositoryUnavailable"))))),
            new AnalysisProcessorControl(),
            CreateCurrentFreshness());

        var result = await coordinator.GetHistoryAsync(Directory.GetCurrentDirectory(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("analysis.repositoryUnavailable", result.Errors[0].Code);
    }

    [Fact]
    public async Task DeleteRunForwardsTheIdentifierAndPreservesNotFinishedError()
    {
        var runId = Guid.NewGuid();
        Guid? deletedRunId = null;
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(deleteRun: (id, _) =>
            {
                deletedRunId = id;
                return Task.FromResult(Result.Fail(OperationError.Conflict(
                    "The analysis run has not finished.", "analysis.runNotFinished")));
            }),
            new AnalysisProcessorControl(),
            CreateCurrentFreshness());

        var result = await coordinator.DeleteRunAsync(runId, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(runId, deletedRunId);
        Assert.Equal("analysis.runNotFinished", result.Errors[0].Code);
    }

    private static AnalysisRunHistoryRecord CreateHistoryRecord(
        long requestedAtUnixMilliseconds,
        string target,
        string? source,
        string freshnessToken) =>
        new(
            Guid.NewGuid(),
            requestedAtUnixMilliseconds,
            requestedAtUnixMilliseconds + 500,
            AnalysisRunState.Completed,
            target,
            source,
            null,
            null,
            0,
            freshnessToken);

    private static AnalysisRunCoordinator CreateCoordinator(
        StubAnalysisRunStore store,
        AnalysisProcessorControl processor,
        ComparisonFreshnessCheck freshness,
        Func<string?, string?, string?, CancellationToken, Task<Result<string>>>? getCurrentToken = null)
    {
        return new AnalysisRunCoordinator(
            store,
            new StubGitComparisonFreshnessChecker(freshness, getCurrentToken: getCurrentToken),
            new PhysicalRepositoryPathResolver(),
            new CanonicalRepositoryPathKeyProvider(),
            processor,
            new StubProviderProfileStore(),
            new ProviderProfilePin(),
            new EngineLaunchMode(false),
            TimeProvider.System,
            NullLogger<AnalysisRunCoordinator>.Instance);
    }

    private static ComparisonFreshnessCheck CreateCurrentFreshness() => new(
        ComparisonFreshnessState.Current,
        new RepositoryDescriptor(
            "change_lens",
            "/repository",
            new BranchRepositoryHead("main", "0123456789abcdef0123456789abcdef01234567")),
        "89abcdef0123456789abcdef0123456789abcdef");

    private static AnalysisRunDetail CreateDetail(Guid runId) => new(
        runId,
        AnalysisRunState.PendingCapture,
        new AnalysisRepositoryIdentity(
            Guid.Parse("5298a1b2-3c4d-4e5f-8a9b-0123456789ab"),
            "change_lens",
            "/repository",
            "/repository",
            "0123456789abcdef0123456789abcdef01234567"),
        new AnalysisComparisonIdentity(
            "refs/heads/main",
            "89abcdef0123456789abcdef0123456789abcdef",
            new string('0', 64)),
            null,
        42,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        false,
        null,
        null,
        null);
}
