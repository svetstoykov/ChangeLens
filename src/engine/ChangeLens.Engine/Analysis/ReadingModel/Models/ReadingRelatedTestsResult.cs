namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of the statically linked test files.
/// </summary>
/// <param name="TotalLinkedFiles">The number of linked test files before the published-file cap.</param>
/// <param name="TotalLinkedCases">The number of test cases before the per-file case cap.</param>
/// <param name="Truncated">Whether a cap or the response budget omitted structural evidence.</param>
/// <param name="Files">The ranked and capped test files.</param>
internal sealed record ReadingRelatedTestsResult(
    int TotalLinkedFiles,
    int TotalLinkedCases,
    bool Truncated,
    IReadOnlyList<ReadingRelatedTestFileResult> Files);
