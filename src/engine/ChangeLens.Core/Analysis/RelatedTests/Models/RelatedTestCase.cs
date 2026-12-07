namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Represents one AST-confirmed test case in a related test file.
/// </summary>
/// <param name="Name">The declared test name. Cannot be <see langword="null" />.</param>
/// <param name="Line">The declaration name line, 1-based.</param>
public sealed record RelatedTestCase(
    string Name,
    int Line);
