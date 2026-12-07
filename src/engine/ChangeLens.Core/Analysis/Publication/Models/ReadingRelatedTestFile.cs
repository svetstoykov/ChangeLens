namespace ChangeLens.Core.Analysis.Publication.Models;

/// <summary>
///     Represents one AST-confirmed test file statically linked to the change.
/// </summary>
/// <param name="Path">The repository-relative test file path. Cannot be <see langword="null" />.</param>
/// <param name="ObjectId">The frozen after blob identifier. Cannot be <see langword="null" />.</param>
/// <param name="Language">The recognized language identifier. Cannot be <see langword="null" />.</param>
/// <param name="TestFramework">The recognized test framework display name, or <see langword="null" />.</param>
/// <param name="LinkKinds">The link signals in stable order. Cannot be <see langword="null" />.</param>
/// <param name="LinkedChangedPaths">The linked changed paths in stable order. Cannot be <see langword="null" />.</param>
/// <param name="LinkedSymbols">The matched changed symbol names in stable order. Cannot be <see langword="null" />.</param>
/// <param name="AreaIds">The attributed area identifiers in stable order. Cannot be <see langword="null" />.</param>
/// <param name="TestCases">The published test cases. Cannot be <see langword="null" />.</param>
public sealed record ReadingRelatedTestFile(
    string Path,
    string ObjectId,
    string Language,
    string? TestFramework,
    IReadOnlyList<string> LinkKinds,
    IReadOnlyList<string> LinkedChangedPaths,
    IReadOnlyList<string> LinkedSymbols,
    IReadOnlyList<string> AreaIds,
    IReadOnlyList<ReadingRelatedTestCase> TestCases);
