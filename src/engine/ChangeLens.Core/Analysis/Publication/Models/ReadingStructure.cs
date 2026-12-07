using ChangeLens.Core.Analysis.RepositoryProfile.Models;

namespace ChangeLens.Core.Analysis.Publication.Models;

/// <summary>
///     Represents the deterministic structural evidence attached to a published reading model.
/// </summary>
/// <param name="Status">The language-coverage status of the change.</param>
/// <param name="UnsupportedChangedFileCount">The number of changed files in unsupported languages.</param>
/// <param name="RepositoryProfile">The detected repository stack profile. Cannot be <see langword="null" />.</param>
/// <param name="CitationSymbols">The resolved enclosing symbol per citation. Cannot be <see langword="null" />.</param>
/// <param name="RelatedTests">The statically linked test files. Cannot be <see langword="null" />.</param>
public sealed record ReadingStructure(
    ReadingStructureStatus Status,
    int UnsupportedChangedFileCount,
    RepositoryStackProfile RepositoryProfile,
    IReadOnlyList<CitationSymbol> CitationSymbols,
    ReadingRelatedTests RelatedTests)
{
    /// <summary>
    ///     Gets the empty structure published for a reading model stored before structural evidence existed.
    /// </summary>
    public static ReadingStructure NotAnalyzed { get; } = new(
        ReadingStructureStatus.NotAnalyzed,
        0,
        new RepositoryStackProfile([], [], string.Empty, 0),
        [],
        ReadingRelatedTests.Empty);
}
