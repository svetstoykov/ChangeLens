using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Support;

/// <summary>
///     Provides caller-selected durable analysis-store outcomes for coordinator integration tests.
/// </summary>
internal sealed class StubAnalysisRunStore(
    Func<AnalysisRunAcceptance, CancellationToken, Task<Result<AnalysisStartOutcome>>>? create = null,
    Func<Guid, long, CancellationToken, Task<Result<AnalysisRunDetail>>>? requestCancellation = null,
    Func<string, Result<AnalysisRunDetail?>>? getActive = null,
    Func<string, CancellationToken, Task<Result<IReadOnlyList<AnalysisRunHistoryRecord>>>>? getHistory = null,
    Func<Guid, CancellationToken, Task<Result>>? deleteRun = null,
    Func<CancellationToken, Task<Result<bool>>>? hasActiveOrPending = null) : IAnalysisRunStore
{
    public Task<Result<AnalysisStartOutcome>> CreateOrReturnActiveAsync(AnalysisRunAcceptance acceptance, CancellationToken cancellationToken) =>
        create?.Invoke(acceptance, cancellationToken)
        ?? throw new NotSupportedException("The create operation was not configured.");

    public Task<Result<AnalysisRunDetail>> GetDetailAsync(Guid runId, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The detail operation was not configured.");

    public Task<Result<AnalysisRunDetail?>> GetActiveByRepositoryAsync(string canonicalRepositoryPathKey, CancellationToken cancellationToken) =>
        getActive is null
            ? throw new NotSupportedException("The active-run operation was not configured.")
            : Task.FromResult(getActive(canonicalRepositoryPathKey));

    public Task<Result<bool>> HasActiveOrPendingAsync(CancellationToken cancellationToken) =>
        hasActiveOrPending?.Invoke(cancellationToken)
        ?? throw new NotSupportedException("The active-work operation was not configured.");

    public Task<Result<AnalysisRunReference?>> GetLastCompletedByRepositoryAsync(
        string canonicalRepositoryPathKey,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException("The last-completed-run operation was not configured.");

    /// <inheritdoc />
    public Task<Result<IReadOnlyList<AnalysisRunHistoryRecord>>> GetHistoryByRepositoryAsync(
        string canonicalRepositoryPathKey,
        CancellationToken cancellationToken) =>
        getHistory?.Invoke(canonicalRepositoryPathKey, cancellationToken)
        ?? throw new NotSupportedException("The history operation was not configured.");

    /// <inheritdoc />
    public Task<Result> DeleteRunAsync(Guid runId, CancellationToken cancellationToken) =>
        deleteRun?.Invoke(runId, cancellationToken)
        ?? throw new NotSupportedException("The delete operation was not configured.");

    public Task<Result<Guid?>> TakeNextPendingAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException("The take operation was not configured.");

    public Task<Result> EstablishStepPlanAsync(Guid runId, IReadOnlyList<AnalysisRunStepPlanEntry> plan, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The plan operation was not configured.");

    public Task<Result<AnalysisRunState>> TransitionStageAsync(
        Guid runId,
        AnalysisRunState expectedCurrentState,
        AnalysisRunState nextState,
        long atUnixMilliseconds,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException("The stage operation was not configured.");

    public Task<Result> BeginStepAsync(Guid runId, string stepId, long atUnixMilliseconds, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The begin-step operation was not configured.");

    public Task<Result<bool>> FinishStepAsync(
        Guid runId,
        AnalysisRunStepOutcome outcome,
        long atUnixMilliseconds,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException("The finish-step operation was not configured.");

    public Task<Result<AnalysisRunDetail>> RequestCancellationAsync(
        Guid runId,
        long atUnixMilliseconds,
        CancellationToken cancellationToken) =>
        requestCancellation?.Invoke(runId, atUnixMilliseconds, cancellationToken)
        ?? throw new NotSupportedException("The cancellation operation was not configured.");

    public Task<Result<bool>> CommitCaptureAsync(
        Guid runId,
        SnapshotCapture capture,
        long capturedAtUnixMilliseconds,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException("The capture-commit operation was not configured.");

    public Task<Result> RecordCorrespondenceCandidateCountAsync(Guid runId, int count, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The count operation was not configured.");

    public Task<Result> RecordDisclosedEvidenceNodeCountAsync(Guid runId, int count, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The count operation was not configured.");

    public Task<Result> RecordDetectedStackAsync(Guid runId, int count, string detail, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The count operation was not configured.");

    public Task<Result> RecordChangedSymbolsAsync(Guid runId, int count, string detail, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The count operation was not configured.");

    public Task<Result> RecordRelatedTestsAsync(Guid runId, int count, string detail, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The count operation was not configured.");

    public Task<Result> RecordValidationRemovalCountAsync(Guid runId, int count, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The count operation was not configured.");

    public Task<Result<bool>> CommitTerminalAsync(
        Guid runId,
        AnalysisTerminalSummary terminal,
        AnalysisReadingProjection? readingProjection,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException("The terminal operation was not configured.");

    public Task<Result<AnalysisReadingProjection?>> GetReadingProjectionAsync(Guid runId, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The projection read was not configured.");

    public Task<Result<SnapshotManifest?>> GetSnapshotManifestAsync(Guid runId, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The manifest read was not configured.");

    public Task<Result<int>> FinalizeCancelledPendingRunsAsync(long atUnixMilliseconds, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The pending-cancellation operation was not configured.");

    public Task<Result<int>> InterruptActiveRunsAsync(long atUnixMilliseconds, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The interruption operation was not configured.");
}
