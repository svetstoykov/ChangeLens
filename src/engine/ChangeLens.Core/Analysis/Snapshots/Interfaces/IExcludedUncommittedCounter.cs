using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.Snapshots.Interfaces;

/// <summary>
///     Defines the finish-time recount of excluded uncommitted file lineages for one analysis run.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. They serve one request and do not need to be thread-safe.
/// </remarks>
public interface IExcludedUncommittedCounter
{
    /// <summary>
    ///     Asynchronously recounts uncommitted file lineages against the run's committed manifest entries.
    /// </summary>
    /// <param name="canonicalPath">The canonical repository root. Cannot be <see langword="null" />.</param>
    /// <param name="committedEntries">The run's committed manifest entries. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">
    ///     A <see cref="CancellationToken" /> to observe while waiting for the task to complete.
    /// </param>
    /// <returns>A task whose result contains the recounted lineage totals.</returns>
    /// <exception cref="OperationCanceledException">
    ///     The <paramref name="cancellationToken" /> is canceled.
    /// </exception>
    Task<Result<ExcludedUncommittedCounts>> CountAsync(
        string canonicalPath,
        IReadOnlyList<SnapshotManifestEntry> committedEntries,
        CancellationToken cancellationToken);
}
