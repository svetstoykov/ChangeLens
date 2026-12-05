using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.RelatedTests.Interfaces;

/// <summary>
///     Defines static discovery of AST-confirmed test files related to a frozen change.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. They read only the captured after tree and never claim that a
///     linked test covers or passes for a change.
/// </remarks>
public interface IRelatedTestDiscoveryService
{
    /// <summary>
    ///     Asynchronously discovers, confirms, links, and ranks related test files for one snapshot.
    /// </summary>
    /// <param name="canonicalPath">The canonical repository root path. Cannot be <see langword="null" />.</param>
    /// <param name="snapshot">The captured snapshot manifest. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while discovering.</param>
    /// <returns>A task whose result contains the capped related-test discovery or a frozen-read failure.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="canonicalPath" /> or <paramref name="snapshot" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="OperationCanceledException">The <paramref name="cancellationToken" /> is canceled.</exception>
    Task<Result<RelatedTestDiscovery>> DiscoverAsync(
        string canonicalPath,
        SnapshotManifest snapshot,
        CancellationToken cancellationToken);
}
