namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents aggregate diagnostics for one source-file extraction.
/// </summary>
/// <param name="SymbolCount">The number of declared symbols found, including syntax-error declarations.</param>
/// <param name="SyntaxErrorSymbolCount">The number of declarations excluded because they overlap syntax errors.</param>
/// <param name="TestDeclarationCount">The number of AST-confirmed test declarations.</param>
/// <param name="ReferenceCount">The number of distinct symbol references.</param>
/// <param name="SyntaxErrorSpans">The 1-based lines covered by syntax-error or missing nodes. Cannot be <see langword="null" />.</param>
/// <param name="Truncated">Whether a per-file cap omitted symbols or references.</param>
public sealed record SymbolExtractionDiagnostics(
    int SymbolCount,
    int SyntaxErrorSymbolCount,
    int TestDeclarationCount,
    int ReferenceCount,
    IReadOnlyList<SymbolLineSpan> SyntaxErrorSpans,
    bool Truncated);
