using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies terminal-run deletion and its dependent-row cleanup against a real SQLite database.
/// </summary>
public sealed class AnalysisRunDeletionPersistenceTests
{
    /// <summary>
    ///     Verifies that deletion removes the run, its steps, and its manifest entries, and that later reads no
    ///     longer find the run.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeleteRunRemovesTheRunItsStepsAndItsManifestEntries()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var cancellationToken = TestContext.Current.CancellationToken;
        var runId = await CreateCapturingRunAsync(fixture);
        await fixture.Store.EstablishStepPlanAsync(
            runId,
            [new AnalysisRunStepPlanEntry("analysis.lifecycle.capture", "engine", "lifecycle", 0, AnalysisStage.Capturing)],
            cancellationToken);
        var capture = fixture.Capture(runId, entryCount: 3, excludedTotal: 1);
        var captured = await fixture.Store.CommitCaptureAsync(runId, capture, 2_500, cancellationToken);
        Assert.True(captured.Data);
        var completed = await fixture.Store.CommitTerminalAsync(
            runId,
            new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 3_000, null, null),
            null,
            cancellationToken);
        Assert.True(completed.Data);

        var deleted = await fixture.Store.DeleteRunAsync(runId, cancellationToken);

        Assert.True(deleted.IsSuccess);
        Assert.False(await fixture.Context.AnalysisRuns.AnyAsync(run => run.RunId == runId, cancellationToken));
        Assert.False(await fixture.Context.AnalysisRunSteps.AnyAsync(step => step.RunId == runId, cancellationToken));
        Assert.False(await fixture.Context.SnapshotManifestEntries.AnyAsync(entry => entry.RunId == runId, cancellationToken));

        var detail = await fixture.Store.GetDetailAsync(runId, cancellationToken);
        Assert.True(detail.IsFailure);
        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(detail.Errors).Code);

        var history = await fixture.Store.GetHistoryByRepositoryAsync(
            AnalysisRunStoreTestFixture.DefaultCanonicalPath,
            cancellationToken);
        Assert.True(history.IsSuccess);
        Assert.Empty(history.Data!);
    }

    /// <summary>
    ///     Verifies that deleting an active run is refused with the not-finished code and leaves the run and its
    ///     steps untouched.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeleteActiveRunIsRefusedWithoutChangingState()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var cancellationToken = TestContext.Current.CancellationToken;
        var runId = await CreateCapturingRunAsync(fixture);
        await fixture.Store.EstablishStepPlanAsync(
            runId,
            [new AnalysisRunStepPlanEntry("analysis.lifecycle.capture", "engine", "lifecycle", 0, AnalysisStage.Capturing)],
            cancellationToken);

        var deleted = await fixture.Store.DeleteRunAsync(runId, cancellationToken);

        Assert.True(deleted.IsFailure);
        Assert.Equal(AnalysisErrorCode.RunNotFinished, Assert.Single(deleted.Errors).Code);
        var run = await fixture.GetRunAsync(runId);
        Assert.Equal(AnalysisRunState.Capturing, run.State);
        Assert.True(await fixture.Context.AnalysisRunSteps.AnyAsync(step => step.RunId == runId, cancellationToken));
    }

    /// <summary>
    ///     Verifies that deleting an unknown run identifier returns the not-found code.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeleteUnknownRunReturnsUnknownRunCode()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();

        var deleted = await fixture.Store.DeleteRunAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.True(deleted.IsFailure);
        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(deleted.Errors).Code);
    }

    private static async Task<Guid> CreateCapturingRunAsync(AnalysisRunStoreTestFixture fixture)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var outcome = await fixture.Store.CreateOrReturnActiveAsync(fixture.Acceptance(), cancellationToken);
        var runId = outcome.Data!.RunId!.Value;
        var taken = await fixture.Store.TakeNextPendingAsync(cancellationToken);
        Assert.Equal(runId, taken.Data);
        return runId;
    }
}
