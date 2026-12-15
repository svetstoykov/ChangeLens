using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.AnalysisRuns.Interfaces;

/// <summary>
///     Defines the explicit atomic durable lifecycle operations for analysis runs.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. They serve one request and do not need to be
///     thread-safe. This interface exposes explicit atomic operations rather than a generic load-mutate-save
///     aggregate API, and analysis state is not split across independent queue, lock, and run stores.
/// </remarks>
public interface IAnalysisRunStore
{
    /// <summary>
    ///     Asynchronously and atomically creates a pending run for the accepted repository, or returns the racing
    ///     active run.
    /// </summary>
    /// <param name="acceptance">The immutable acceptance request. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the durable start outcome.</returns>
    Task<Result<AnalysisStartOutcome>> CreateOrReturnActiveAsync(AnalysisRunAcceptance acceptance, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously reads the current detail for one run.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the detail, or a failure with <c>analysis.unknownRun</c>.</returns>
    Task<Result<AnalysisRunDetail>> GetDetailAsync(Guid runId, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously reads the active run detail for a canonical repository, if one exists.
    /// </summary>
    /// <param name="canonicalRepositoryPathKey">The canonical repository path key. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the active detail, or <see langword="null" /> when none exists.</returns>
    Task<Result<AnalysisRunDetail?>> GetActiveByRepositoryAsync(string canonicalRepositoryPathKey, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously determines whether any repository has an active or pending analysis run.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task whose result is <see langword="true" /> when any repository has an active or pending run; otherwise,
    ///     <see langword="false" />.
    /// </returns>
    Task<Result<bool>> HasActiveOrPendingAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously reads the most recently completed run for a canonical repository, if one exists.
    /// </summary>
    /// <param name="canonicalRepositoryPathKey">The canonical repository path key. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task whose result contains the reference to the most recently completed run, or <see langword="null" />
    ///     when the repository has no completed run.
    /// </returns>
    Task<Result<AnalysisRunReference?>> GetLastCompletedByRepositoryAsync(
        string canonicalRepositoryPathKey,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously reads every terminal run for a canonical repository, newest request first.
    /// </summary>
    /// <param name="canonicalRepositoryPathKey">The canonical repository path key. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the terminal runs in descending request order.</returns>
    Task<Result<IReadOnlyList<AnalysisRunHistoryRecord>>> GetHistoryByRepositoryAsync(
        string canonicalRepositoryPathKey,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously deletes one terminal run and every dependent row in one transaction.
    /// </summary>
    /// <param name="runId">The identifier of the run to delete.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task representing the asynchronous operation. Fails with <c>analysis.unknownRun</c> when no run matches and
    ///     with <c>analysis.runNotFinished</c> when the run is still active.
    /// </returns>
    Task<Result> DeleteRunAsync(Guid runId, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously and atomically takes the oldest pending run that carries no durable cancellation request.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the taken run identifier, or <see langword="null" /> when none is available.</returns>
    Task<Result<Guid?>> TakeNextPendingAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously establishes the deterministic step plan for a taken run.
    /// </summary>
    /// <param name="runId">The taken run identifier.</param>
    /// <param name="plan">The ordered step-plan entries. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task<Result> EstablishStepPlanAsync(Guid runId, IReadOnlyList<AnalysisRunStepPlanEntry> plan, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously transitions a run to its next expected active stage.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="expectedCurrentState">The state the run must currently hold.</param>
    /// <param name="nextState">The next durable state.</param>
    /// <param name="atUnixMilliseconds">The transition timestamp.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the current durable state after the attempt.</returns>
    Task<Result<AnalysisRunState>> TransitionStageAsync(
        Guid runId,
        AnalysisRunState expectedCurrentState,
        AnalysisRunState nextState,
        long atUnixMilliseconds,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously begins one planned step from <see cref="AnalysisRunStepState.Pending" />.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="stepId">The stable step identifier. Cannot be <see langword="null" />.</param>
    /// <param name="atUnixMilliseconds">The start timestamp.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task<Result> BeginStepAsync(Guid runId, string stepId, long atUnixMilliseconds, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously and conditionally finishes one planned step with its durable outcome from
    ///     <see cref="AnalysisRunStepState.Running" />. Only the call that observes the step still running commits.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="outcome">The step outcome. Cannot be <see langword="null" />.</param>
    /// <param name="atUnixMilliseconds">The finish timestamp.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result is <see langword="true" /> when this call committed the step outcome.</returns>
    Task<Result<bool>> FinishStepAsync(Guid runId, AnalysisRunStepOutcome outcome, long atUnixMilliseconds, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously and durably requests cancellation for a run exactly once.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="atUnixMilliseconds">The request timestamp.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task whose result contains the current detail, or a failure with <c>analysis.unknownRun</c>.
    /// </returns>
    Task<Result<AnalysisRunDetail>> RequestCancellationAsync(Guid runId, long atUnixMilliseconds, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously and conditionally commits the captured snapshot manifest header and its entries together,
    ///     atomically with the capture cut. Only the first successful call for a run commits.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="capture">The completed capture. Cannot be <see langword="null" />.</param>
    /// <param name="capturedAtUnixMilliseconds">The capture-completion timestamp.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result is <see langword="true" /> when this call committed the capture.</returns>
    Task<Result<bool>> CommitCaptureAsync(
        Guid runId,
        SnapshotCapture capture,
        long capturedAtUnixMilliseconds,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously records the number of unchanged files correspondence ranking returned, while the run is active.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="count">The non-negative candidate count.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation. A run that is no longer active is left unchanged.</returns>
    Task<Result> RecordCorrespondenceCandidateCountAsync(Guid runId, int count, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously records the number of evidence nodes context policy disclosed, while the run is active.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="count">The non-negative disclosed-node count.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation. A run that is no longer active is left unchanged.</returns>
    Task<Result> RecordDisclosedEvidenceNodeCountAsync(Guid runId, int count, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously records the detected repository-stack count and summary while the run is active.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="count">The non-negative detected-ecosystem count.</param>
    /// <param name="detail">The concise stack summary.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation. A run that is no longer active is left unchanged.</returns>
    Task<Result> RecordDetectedStackAsync(Guid runId, int count, string detail, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously records the parsed changed-symbol count and summary while the run is active.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="count">The non-negative parsed-declaration count.</param>
    /// <param name="detail">The concise changed-file and language summary.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation. A run that is no longer active is left unchanged.</returns>
    Task<Result> RecordChangedSymbolsAsync(Guid runId, int count, string detail, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously records the statically linked test count and summary while the run is active.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="count">The non-negative linked test-case count.</param>
    /// <param name="detail">The concise related-test summary.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation. A run that is no longer active is left unchanged.</returns>
    Task<Result> RecordRelatedTestsAsync(Guid runId, int count, string detail, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously records the number of draft items mechanical validation removed, while the run is active.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="count">The non-negative removal count.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task representing the asynchronous operation. A run that is no longer active is left unchanged.</returns>
    Task<Result> RecordValidationRemovalCountAsync(Guid runId, int count, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously and conditionally commits one terminal outcome. Only the first successful call for a run
    ///     commits.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="terminal">The strict terminal summary. Cannot be <see langword="null" />.</param>
    /// <param name="readingProjection">
    ///     The renderable projection stored in the same update as the terminal state, or <see langword="null" /> to store
    ///     none.
    /// </param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result is <see langword="true" /> when this call committed the terminal state.</returns>
    Task<Result<bool>> CommitTerminalAsync(
        Guid runId,
        AnalysisTerminalSummary terminal,
        AnalysisReadingProjection? readingProjection,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously reads the stored renderable projection of one run.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task whose result contains the projection when the run is <see cref="AnalysisRunState.Completed" /> or
    ///     <see cref="AnalysisRunState.CompletedWithLimitations" /> and stores both documents; otherwise,
    ///     <see langword="null" />. Fails with <c>analysis.unknownRun</c> when no run matches.
    /// </returns>
    Task<Result<AnalysisReadingProjection?>> GetReadingProjectionAsync(Guid runId, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously reads the frozen snapshot manifest committed for one run.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task whose result contains the manifest, with entries ordered by path, when the run has committed its capture;
    ///     otherwise, <see langword="null" />. Fails with <c>analysis.unknownRun</c> when no run matches.
    /// </returns>
    Task<Result<SnapshotManifest?>> GetSnapshotManifestAsync(Guid runId, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously and conditionally commits <see cref="AnalysisRunState.Cancelled" /> for every pending run
    ///     that already carries a durable cancellation request, without taking or running them.
    /// </summary>
    /// <param name="atUnixMilliseconds">The terminal timestamp.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the number of rows finalized.</returns>
    Task<Result<int>> FinalizeCancelledPendingRunsAsync(long atUnixMilliseconds, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously marks every still-active row as <see cref="AnalysisRunState.Interrupted" /> during processor startup.
    /// </summary>
    /// <remarks>
    ///     Correct only because exactly one engine process owns the local-state database at a time, so every active row
    ///     observed before this process starts processing is an orphan of an earlier process. Call this once, from
    ///     <c>AnalysisProcessorHost.StartAsync</c>, before the protocol host begins reading requests.
    /// </remarks>
    /// <param name="atUnixMilliseconds">The interruption timestamp.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>A task whose result contains the number of rows interrupted.</returns>
    Task<Result<int>> InterruptActiveRunsAsync(long atUnixMilliseconds, CancellationToken cancellationToken);
}
