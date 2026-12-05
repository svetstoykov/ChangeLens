namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of the deterministic structural evidence attached to a reading model.
/// </summary>
/// <param name="Status">The language-coverage status wire value.</param>
/// <param name="UnsupportedChangedFileCount">The number of changed files in unsupported languages.</param>
/// <param name="RepositoryProfile">The detected repository stack profile.</param>
/// <param name="CitationSymbols">The resolved enclosing symbol per citation.</param>
/// <param name="RelatedTests">The statically linked test files.</param>
internal sealed record ReadingStructureResult(
    string Status,
    int UnsupportedChangedFileCount,
    ReadingRepositoryProfileResult RepositoryProfile,
    IReadOnlyList<ReadingCitationSymbolResult> CitationSymbols,
    ReadingRelatedTestsResult RelatedTests);
