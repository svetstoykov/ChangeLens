namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Represents the statically linked test files for one frozen snapshot.
/// </summary>
/// <param name="Files">The ranked and capped test files. Cannot be <see langword="null" />.</param>
/// <param name="TotalLinkedFiles">The number of linked test files before the published-file cap.</param>
/// <param name="TotalLinkedCases">The number of test cases before the per-file case cap.</param>
/// <param name="Truncated">Whether a cap omitted a linked file, test case, or candidate.</param>
/// <param name="Diagnostics">The discovery diagnostics. Cannot be <see langword="null" />.</param>
public sealed record RelatedTestDiscovery(
    IReadOnlyList<RelatedTestFile> Files,
    int TotalLinkedFiles,
    int TotalLinkedCases,
    bool Truncated,
    RelatedTestDiagnostics Diagnostics);
