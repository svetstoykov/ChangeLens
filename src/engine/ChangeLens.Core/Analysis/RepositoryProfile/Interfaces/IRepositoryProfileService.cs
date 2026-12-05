using ChangeLens.Core.Analysis.RepositoryProfile.Models;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Interfaces;

/// <summary>
///     Defines manifest-based stack profiling of one frozen repository snapshot.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. They read only the captured after tree and never open the
///     worktree.
/// </remarks>
public interface IRepositoryProfileService
{
    /// <summary>
    ///     Asynchronously reads the captured manifests and builds the repository stack profile.
    /// </summary>
    /// <param name="canonicalPath">The canonical repository root path. Cannot be <see langword="null" />.</param>
    /// <param name="snapshot">The captured snapshot manifest. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while profiling.</param>
    /// <returns>A task whose result contains the capped stack profile or a frozen-read failure.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="canonicalPath" /> or <paramref name="snapshot" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="OperationCanceledException">The <paramref name="cancellationToken" /> is canceled.</exception>
    Task<Result<RepositoryStackProfile>> AnalyzeAsync(string canonicalPath, SnapshotManifest snapshot, CancellationToken cancellationToken);
}
