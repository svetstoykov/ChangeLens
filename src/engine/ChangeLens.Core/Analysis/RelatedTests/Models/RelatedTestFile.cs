using ChangeLens.Core.Analysis.Symbols.Models;

namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Represents one AST-confirmed test file statically linked to changed source files.
/// </summary>
/// <param name="Path">The repository-relative test file path. Cannot be <see langword="null" />.</param>
/// <param name="ObjectId">The 40-hex frozen after blob identifier. Cannot be <see langword="null" />.</param>
/// <param name="Language">The recognized language identifier. Cannot be <see langword="null" />.</param>
/// <param name="TestFramework">The recognized test framework, or <see langword="null" /> when generic.</param>
/// <param name="LinkKinds">The link signals in stable order. Cannot be <see langword="null" />.</param>
/// <param name="LinkedChangedPaths">The changed paths linked to this test file in stable order. Cannot be <see langword="null" />.</param>
/// <param name="LinkedSymbols">The matched changed symbol names in stable order. Cannot be <see langword="null" />.</param>
/// <param name="TestCases">The published test cases in declaration order. Cannot be <see langword="null" />.</param>
public sealed record RelatedTestFile(
    string Path,
    string ObjectId,
    string Language,
    TestFramework? TestFramework,
    IReadOnlyList<RelatedTestLinkKind> LinkKinds,
    IReadOnlyList<string> LinkedChangedPaths,
    IReadOnlyList<string> LinkedSymbols,
    IReadOnlyList<RelatedTestCase> TestCases);
