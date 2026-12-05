using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.Symbols.Interfaces;

/// <summary>
///     Defines resolution of the innermost clean declaration that encloses a citation.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. They serve one analysis request and do not need to be
///     thread-safe.
/// </remarks>
public interface ISymbolIndexService
{
    /// <summary>
    ///     Asynchronously resolves the innermost clean symbol for one citation on its captured side.
    /// </summary>
    /// <param name="canonicalPath">The canonical repository root path. Cannot be <see langword="null" />.</param>
    /// <param name="snapshot">The captured snapshot manifest. Cannot be <see langword="null" />.</param>
    /// <param name="citation">The citation to resolve. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while resolving.</param>
    /// <returns>A task whose result contains the resolved symbol or no symbol when none is verified.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="canonicalPath" />, <paramref name="snapshot" />, or <paramref name="citation" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <exception cref="OperationCanceledException">The <paramref name="cancellationToken" /> is canceled.</exception>
    Task<Result<EnclosingSymbolResult>> FindEnclosingAsync(
        string canonicalPath,
        SnapshotManifest snapshot,
        SymbolCitation citation,
        CancellationToken cancellationToken);
}
