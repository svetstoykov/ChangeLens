namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents the enclosing-symbol resolution for one citation.
/// </summary>
/// <param name="Symbol">The innermost clean enclosing symbol, or <see langword="null" /> when none is verified.</param>
/// <param name="Language">The recognized language identifier, or <see langword="null" /> for an unsupported path.</param>
/// <param name="Diagnostics">The lookup diagnostics. Cannot be <see langword="null" />.</param>
public sealed record EnclosingSymbolResult(
    DeclaredSymbol? Symbol,
    string? Language,
    SymbolIndexDiagnostics Diagnostics);
