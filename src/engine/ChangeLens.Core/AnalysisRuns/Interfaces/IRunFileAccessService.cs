using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.AnalysisRuns.Interfaces;

/// <summary>
///     Defines read-only access to the files of a completed run's frozen snapshot.
/// </summary>
/// <remarks>
///     Implementations are scoped and are not required to be thread-safe.
/// </remarks>
public interface IRunFileAccessService
{
    /// <summary>
    ///     Asynchronously lists the files changed by a completed run, in manifest order.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the changed files. Fails with
    ///     <c>analysis.unknownRun</c> when no run matches and <c>analysis.runNotCompleted</c> when the run has not completed.
    /// </returns>
    Task<Result<IReadOnlyList<RunChangedFile>>> ListChangedFilesAsync(Guid runId, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously reads one side of one file from a completed run's frozen snapshot.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <param name="path">The repository-relative path to read. Cannot be <see langword="null" />.</param>
    /// <param name="side">The side to read.</param>
    /// <param name="citedObjectId">
    ///     The blob identifier the run's reading model cites for an unchanged file at <paramref name="path" />, or
    ///     <see langword="null" /> when the caller has none. It applies only when the manifest has no matching entry.
    /// </param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the file side. Fails with
    ///     <c>analysis.unknownRun</c>, <c>analysis.runNotCompleted</c>, or <c>analysis.fileNotInRun</c> when the run or
    ///     path cannot be resolved.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    Task<Result<RunFileContent>> ReadFileAsync(
        Guid runId,
        string path,
        RunFileSide side,
        string? citedObjectId,
        CancellationToken cancellationToken);
}
