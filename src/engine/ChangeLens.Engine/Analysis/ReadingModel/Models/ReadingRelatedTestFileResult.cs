namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of one statically linked test file.
/// </summary>
/// <param name="Path">The repository-relative test file path.</param>
/// <param name="ObjectId">The frozen after blob identifier.</param>
/// <param name="Language">The recognized language identifier.</param>
/// <param name="TestFramework">The recognized test framework display name, or <see langword="null" />.</param>
/// <param name="LinkKinds">The link signals in stable order.</param>
/// <param name="LinkedChangedPaths">The linked changed paths in stable order.</param>
/// <param name="LinkedSymbols">The matched changed symbol names in stable order.</param>
/// <param name="AreaIds">The attributed area identifiers in stable order.</param>
/// <param name="TestCases">The published test cases.</param>
internal sealed record ReadingRelatedTestFileResult(
    string Path,
    string ObjectId,
    string Language,
    string? TestFramework,
    IReadOnlyList<string> LinkKinds,
    IReadOnlyList<string> LinkedChangedPaths,
    IReadOnlyList<string> LinkedSymbols,
    IReadOnlyList<string> AreaIds,
    IReadOnlyList<ReadingRelatedTestCaseResult> TestCases);
