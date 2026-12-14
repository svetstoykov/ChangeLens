using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies the finish-time excluded uncommitted recount against a real SQLite database.
/// </summary>
public sealed class AnalysisRunFinishExcludedCountTests
{
    /// <summary>
    ///     Verifies that both completed terminal kinds overwrite the capture-time excluded columns with the
    ///     finish-time count for the run's committed entries.
    /// </summary>
    /// <param name="terminalKind">The completed terminal kind.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(AnalysisTerminalKind.Completed)]
    [InlineData(AnalysisTerminalKind.CompletedWithLimitations)]
    public async Task CompletedRunsStoreFinishTimeExcludedCounts(AnalysisTerminalKind terminalKind)
    {
        var recount = new ExcludedUncommittedCounts(7, 3, 2, 1, 1);
        var counter = new StubExcludedUncommittedCounter(Result.Success(recount));
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync(counter);
        var cancellationToken = TestContext.Current.CancellationToken;
        var runId = await CaptureRunAsync(fixture, excludedTotal: 2, entryCount: 3);
        var limitationCount = terminalKind == AnalysisTerminalKind.CompletedWithLimitations ? 1 : (int?)null;

        var commit = await fixture.Store.CommitTerminalAsync(
            runId,
            new AnalysisTerminalSummary(terminalKind, 3_000, limitationCount, null),
            null,
            cancellationToken);

        Assert.True(commit.Data);
        var run = await fixture.GetRunAsync(runId);
        Assert.Equal(7, run.ExcludedUncommittedTotal);
        Assert.Equal(3, run.ExcludedStagedCount);
        Assert.Equal(2, run.ExcludedUnstagedCount);
        Assert.Equal(1, run.ExcludedUntrackedCount);
        Assert.Equal(1, run.ExcludedConflictedCount);
        Assert.Equal(1, counter.CallCount);
        Assert.Equal(AnalysisRunStoreTestFixture.DefaultCanonicalPath, counter.LastCanonicalPath);
        Assert.Equal(
            Enumerable.Range(0, 3).Select(index => $"file-{index}.txt"),
            counter.LastCommittedEntries.Select(entry => entry.Path));
        Assert.All(
            counter.LastCommittedEntries,
            entry => Assert.Equal(SnapshotChangeCategory.Modified, entry.Category));
    }

    /// <summary>
    ///     Verifies that a failed recount keeps the capture-time counts and still completes the run normally.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FailedRecountKeepsCaptureTimeCountsAndCompletesTheRun()
    {
        var counter = new StubExcludedUncommittedCounter();
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync(counter);
        var cancellationToken = TestContext.Current.CancellationToken;
        var runId = await CaptureRunAsync(fixture, excludedTotal: 3);

        var commit = await fixture.Store.CommitTerminalAsync(
            runId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 3_000, null, null),
            null,
            cancellationToken);

        Assert.True(commit.Data);
        var run = await fixture.GetRunAsync(runId);
        Assert.Equal(AnalysisRunState.Completed, run.State);
        Assert.Equal(3, run.ExcludedUncommittedTotal);
        Assert.Equal(3, run.ExcludedStagedCount);
        Assert.Equal(0, run.ExcludedUnstagedCount);
        Assert.Equal(1, counter.CallCount);
    }

    /// <summary>
    ///     Verifies that a run with a source reference is not recounted at finish and keeps its zero capture-time
    ///     counts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SourceRunIsNotRecountedAtFinish()
    {
        var counter = new StubExcludedUncommittedCounter(
            Result.Success(new ExcludedUncommittedCounts(9, 9, 0, 0, 0)));
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync(counter);
        var cancellationToken = TestContext.Current.CancellationToken;
        var runId = await CaptureRunAsync(fixture, excludedTotal: 0, sourceReference: "refs/heads/feature");

        var commit = await fixture.Store.CommitTerminalAsync(
            runId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 3_000, null, null),
            null,
            cancellationToken);

        Assert.True(commit.Data);
        var run = await fixture.GetRunAsync(runId);
        Assert.Equal(0, run.ExcludedUncommittedTotal);
        Assert.Equal(0, counter.CallCount);
    }

    /// <summary>
    ///     Verifies that a completed run that never committed a capture is not recounted and keeps its null
    ///     excluded columns.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompletedRunWithoutCaptureIsNotRecounted()
    {
        var counter = new StubExcludedUncommittedCounter(
            Result.Success(new ExcludedUncommittedCounts(9, 9, 0, 0, 0)));
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync(counter);
        var cancellationToken = TestContext.Current.CancellationToken;
        var outcome = await fixture.Store.CreateOrReturnActiveAsync(fixture.Acceptance(), cancellationToken);
        var runId = outcome.Data!.RunId!.Value;

        var commit = await fixture.Store.CommitTerminalAsync(
            runId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 3_000, null, null),
            null,
            cancellationToken);

        Assert.True(commit.Data);
        var run = await fixture.GetRunAsync(runId);
        Assert.Equal(AnalysisRunState.Completed, run.State);
        Assert.Null(run.ExcludedUncommittedTotal);
        Assert.Equal(0, counter.CallCount);
    }

    /// <summary>
    ///     Verifies that a failed terminal commit keeps its capture-time counts without recounting.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FailedTerminalRunIsNotRecounted()
    {
        var counter = new StubExcludedUncommittedCounter(
            Result.Success(new ExcludedUncommittedCounts(9, 9, 0, 0, 0)));
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync(counter);
        var cancellationToken = TestContext.Current.CancellationToken;
        var runId = await CaptureRunAsync(fixture, excludedTotal: 2);

        var commit = await fixture.Store.CommitTerminalAsync(
            runId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Failed, 3_000, null, "analysis.captureFailed"),
            null,
            cancellationToken);

        Assert.True(commit.Data);
        var run = await fixture.GetRunAsync(runId);
        Assert.Equal(AnalysisRunState.Failed, run.State);
        Assert.Equal(2, run.ExcludedUncommittedTotal);
        Assert.Equal(0, counter.CallCount);
    }

    private static async Task<Guid> CaptureRunAsync(
        AnalysisRunStoreTestFixture fixture,
        int excludedTotal,
        int entryCount = 2,
        string? sourceReference = null)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var runId = await fixture.CreateCapturingRunAsync(sourceReference);
        var capture = fixture.Capture(runId, entryCount, excludedTotal, sourceReference);
        var committed = await fixture.Store.CommitCaptureAsync(runId, capture, 2_500, cancellationToken);
        Assert.True(committed.Data);
        return runId;
    }
}
