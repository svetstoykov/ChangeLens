namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents the clean declarations, test declarations, and references of one source file.
/// </summary>
/// <param name="Symbols">The declared symbols including syntax-error declarations. Cannot be <see langword="null" />.</param>
/// <param name="TestDeclarations">The AST-confirmed test declarations. Cannot be <see langword="null" />.</param>
/// <param name="References">The distinct normalized references. Cannot be <see langword="null" />.</param>
/// <param name="Diagnostics">The extraction diagnostics. Cannot be <see langword="null" />.</param>
public sealed record SymbolExtractionResult(
    IReadOnlyList<DeclaredSymbol> Symbols,
    IReadOnlyList<TestDeclaration> TestDeclarations,
    IReadOnlyList<SymbolReference> References,
    SymbolExtractionDiagnostics Diagnostics)
{
    /// <summary>
    ///     Gets the declarations that do not overlap a syntax-error or missing node.
    /// </summary>
    public IReadOnlyList<DeclaredSymbol> VerifiedSymbols => this.Symbols.Where(symbol => !symbol.HasSyntaxError).ToArray();
}
