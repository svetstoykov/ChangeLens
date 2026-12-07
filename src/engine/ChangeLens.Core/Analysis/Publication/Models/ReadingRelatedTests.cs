namespace ChangeLens.Core.Analysis.Publication.Models;

/// <summary>
///     Represents the statically linked test files published for one change.
/// </summary>
/// <param name="TotalLinkedFiles">The number of linked test files before the published-file cap.</param>
/// <param name="TotalLinkedCases">The number of test cases before the per-file case cap.</param>
/// <param name="Truncated">Whether a cap or the response budget omitted structural evidence.</param>
/// <param name="Files">The ranked and capped test files. Cannot be <see langword="null" />.</param>
public sealed record ReadingRelatedTests(
    int TotalLinkedFiles,
    int TotalLinkedCases,
    bool Truncated,
    IReadOnlyList<ReadingRelatedTestFile> Files)
{
    /// <summary>
    ///     Gets the empty related-test section.
    /// </summary>
    public static ReadingRelatedTests Empty { get; } = new(0, 0, false, []);
}
