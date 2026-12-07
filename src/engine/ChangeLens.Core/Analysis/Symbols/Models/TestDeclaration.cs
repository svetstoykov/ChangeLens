namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents one AST-confirmed test declaration.
/// </summary>
/// <param name="Name">The declared test name. Cannot be <see langword="null" />.</param>
/// <param name="Line">The declaration name line, 1-based.</param>
/// <param name="Framework">The recognized test framework, or <see langword="null" /> when the declaration is generic.</param>
public sealed record TestDeclaration(
    string Name,
    int Line,
    TestFramework? Framework);
