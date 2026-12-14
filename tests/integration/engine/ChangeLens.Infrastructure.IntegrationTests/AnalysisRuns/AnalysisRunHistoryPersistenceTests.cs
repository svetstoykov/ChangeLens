using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies the terminal-run history query against a real SQLite database.
/// </summary>
public sealed class AnalysisRunHistoryPersistenceTests
{
    private const string MixedSeverityReadingModelJson = """
        {"findings":[{"severity":"critical"},{"severity":"critical"},{"severity":"warning"},{"severity":"info"},{"severity":"question"},{"severity":"unknown"}]}
        """;

    private static readonly AnalysisRunState[] TerminalStates =
    [
        AnalysisRunState.Completed,
        AnalysisRunState.CompletedWithLimitations,
        AnalysisRunState.Cancelled,
        AnalysisRunState.Failed,
        AnalysisRunState.Interrupted,
    ];

    /// <summary>
    ///     Verifies that history lists every terminal run newest first, excludes the active run and another
    ///     repository, and maps each terminal outcome with its stored facts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task HistoryReturnsEveryTerminalRunNewestFirstAndExcludesActiveAndOtherRepositories()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var cancellationToken = TestContext.Current.CancellationToken;

        var completedRunId = await CreateCapturingRunAsync(fixture, 1_000, "refs/heads/feature");
        await CaptureAsync(fixture, completedRunId, excludedTotal: 4, sourceReference: "refs/heads/feature");
        var completedCommit = await fixture.Store.CommitTerminalAsync(
            completedRunId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 2_000, null, null),
            new AnalysisReadingProjection(MixedSeverityReadingModelJson, "[]"),
            cancellationToken);
        Assert.True(completedCommit.Data);

        var failedRunId = await CreateCapturingRunAsync(fixture, 2_000);
        await CaptureAsync(fixture, failedRunId, excludedTotal: 5);
        var failedCommit = await fixture.Store.CommitTerminalAsync(
            failedRunId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Failed, 3_000, null, "analysis.captureFailed"),
            null,
            cancellationToken);
        Assert.True(failedCommit.Data);

        var cancelledRunId = await CreateCapturingRunAsync(fixture, 3_000);
        await CaptureAsync(fixture, cancelledRunId, excludedTotal: 6);
        var cancelledCommit = await fixture.Store.CommitTerminalAsync(
            cancelledRunId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Cancelled, 4_000, null, null),
            null,
            cancellationToken);
        Assert.True(cancelledCommit.Data);

        var interruptedRunId = await CreateCapturingRunAsync(fixture, 4_000);
        await CaptureAsync(fixture, interruptedRunId, excludedTotal: 7);
        var interrupted = await fixture.Store.InterruptActiveRunsAsync(4_500, cancellationToken);
        Assert.Equal(1, interrupted.Data);

        var activeRunId = await CreateCapturingRunAsync(fixture, 5_000);

        await fixture.SeedRepositoryAsync("/repository-other");
        var otherOutcome = await fixture.Store.CreateOrReturnActiveAsync(
            fixture.Acceptance("/repository-other", requestedAtUnixMilliseconds: 6_000),
            cancellationToken);
        var otherRunId = otherOutcome.Data!.RunId!.Value;
        var otherCommit = await fixture.Store.CommitTerminalAsync(
            otherRunId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 7_000, null, null),
            null,
            cancellationToken);
        Assert.True(otherCommit.Data);

        var history = await fixture.Store.GetHistoryByRepositoryAsync(
            AnalysisRunStoreTestFixture.DefaultCanonicalPath,
            cancellationToken);

        Assert.True(history.IsSuccess);
        var runs = history.Data!;
        Assert.Equal(
            new[] { interruptedRunId, cancelledRunId, failedRunId, completedRunId },
            runs.Select(entry => entry.RunId));
        Assert.DoesNotContain(runs, entry => entry.RunId == activeRunId);
        Assert.DoesNotContain(runs, entry => entry.RunId == otherRunId);
        Assert.All(runs, entry => Assert.Contains(entry.State, TerminalStates));
        Assert.Equal(
            runs.Select(entry => entry.RequestedAtUnixMilliseconds).OrderByDescending(value => value),
            runs.Select(entry => entry.RequestedAtUnixMilliseconds));

        var interruptedEntry = runs[0];
        Assert.Equal(AnalysisRunState.Interrupted, interruptedEntry.State);
        Assert.Equal(4_500, interruptedEntry.TerminalAtUnixMilliseconds);
        Assert.Equal(7, interruptedEntry.ExcludedUncommittedTotal);
        Assert.Null(interruptedEntry.Source);
        Assert.Null(interruptedEntry.FailureCode);
        Assert.Null(interruptedEntry.FindingCounts);

        var cancelledEntry = runs[1];
        Assert.Equal(AnalysisRunState.Cancelled, cancelledEntry.State);
        Assert.Equal(4_000, cancelledEntry.TerminalAtUnixMilliseconds);
        Assert.Equal(6, cancelledEntry.ExcludedUncommittedTotal);
        Assert.Null(cancelledEntry.FailureCode);
        Assert.Null(cancelledEntry.FindingCounts);

        var failedEntry = runs[2];
        Assert.Equal(AnalysisRunState.Failed, failedEntry.State);
        Assert.Equal(3_000, failedEntry.TerminalAtUnixMilliseconds);
        Assert.Equal(5, failedEntry.ExcludedUncommittedTotal);
        Assert.Equal("analysis.captureFailed", failedEntry.FailureCode);
        Assert.Null(failedEntry.FindingCounts);

        var completedEntry = runs[3];
        Assert.Equal(AnalysisRunState.Completed, completedEntry.State);
        Assert.Equal(2_000, completedEntry.TerminalAtUnixMilliseconds);
        Assert.Equal(4, completedEntry.ExcludedUncommittedTotal);
        Assert.Equal("main", completedEntry.Target);
        Assert.Equal("refs/heads/feature", completedEntry.Source);
        Assert.Null(completedEntry.FailureCode);
        Assert.Equal(new AnalysisRunFindingCounts(2, 1, 2), completedEntry.FindingCounts);
        Assert.Equal("freshness-token", completedEntry.FreshnessToken);
    }

    /// <summary>
    ///     Verifies that history omits finding counts for an unreadable reading model and maps an empty findings
    ///     array to zero counts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task HistoryOmitsUnreadableReadingModelAndCountsEmptyFindingsAsZero()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var cancellationToken = TestContext.Current.CancellationToken;

        var unreadableRunId = await CreateCapturingRunAsync(fixture, 1_000);
        await CaptureAsync(fixture, unreadableRunId, excludedTotal: 0);
        var unreadableCommit = await fixture.Store.CommitTerminalAsync(
            unreadableRunId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 2_000, null, null),
            new AnalysisReadingProjection("{not json", "[]"),
            cancellationToken);
        Assert.True(unreadableCommit.Data);

        var emptyFindingsRunId = await CreateCapturingRunAsync(fixture, 2_000);
        await CaptureAsync(fixture, emptyFindingsRunId, excludedTotal: 0);
        var emptyFindingsCommit = await fixture.Store.CommitTerminalAsync(
            emptyFindingsRunId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.CompletedWithLimitations, 3_000, 1, null),
            new AnalysisReadingProjection("""{"findings":[]}""", "[]"),
            cancellationToken);
        Assert.True(emptyFindingsCommit.Data);

        var history = await fixture.Store.GetHistoryByRepositoryAsync(
            AnalysisRunStoreTestFixture.DefaultCanonicalPath,
            cancellationToken);

        Assert.True(history.IsSuccess);
        Assert.Equal(2, history.Data!.Count);
        Assert.Null(history.Data[1].FindingCounts);
        Assert.Equal(new AnalysisRunFindingCounts(0, 0, 0), history.Data[0].FindingCounts);
        Assert.Equal(AnalysisRunState.CompletedWithLimitations, history.Data[0].State);
    }

    /// <summary>
    ///     Verifies that a terminal run that never committed a capture reports a zero excluded total and its
    ///     stored terminal timestamp.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task HistoryReportsZeroExcludedTotalForTerminalRunWithoutCapture()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var cancellationToken = TestContext.Current.CancellationToken;
        var outcome = await fixture.Store.CreateOrReturnActiveAsync(
            fixture.Acceptance(requestedAtUnixMilliseconds: 1_000),
            cancellationToken);
        var runId = outcome.Data!.RunId!.Value;
        var commit = await fixture.Store.CommitTerminalAsync(
            runId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Cancelled, 2_000, null, null),
            null,
            cancellationToken);
        Assert.True(commit.Data);

        var history = await fixture.Store.GetHistoryByRepositoryAsync(
            AnalysisRunStoreTestFixture.DefaultCanonicalPath,
            cancellationToken);

        Assert.True(history.IsSuccess);
        var entry = Assert.Single(history.Data!);
        Assert.Equal(runId, entry.RunId);
        Assert.Equal(0, entry.ExcludedUncommittedTotal);
        Assert.Equal(2_000, entry.TerminalAtUnixMilliseconds);
        Assert.Null(entry.FindingCounts);
    }

    private static async Task<Guid> CreateCapturingRunAsync(
        AnalysisRunStoreTestFixture fixture,
        long requestedAtUnixMilliseconds,
        string? sourceReference = null)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var outcome = await fixture.Store.CreateOrReturnActiveAsync(
            fixture.Acceptance(
                requestedAtUnixMilliseconds: requestedAtUnixMilliseconds,
                sourceReference: sourceReference),
            cancellationToken);
        var runId = outcome.Data!.RunId!.Value;
        var taken = await fixture.Store.TakeNextPendingAsync(cancellationToken);
        Assert.Equal(runId, taken.Data);
        return runId;
    }

    private static async Task CaptureAsync(
        AnalysisRunStoreTestFixture fixture,
        Guid runId,
        int excludedTotal,
        string? sourceReference = null)
    {
        var capture = fixture.Capture(runId, entryCount: 2, excludedTotal, sourceReference);
        var committed = await fixture.Store.CommitCaptureAsync(
            runId, capture, 2_500, TestContext.Current.CancellationToken);
        Assert.True(committed.Data);
    }
}
