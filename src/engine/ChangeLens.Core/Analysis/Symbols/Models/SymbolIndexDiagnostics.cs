namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents progress diagnostics for one enclosing-symbol lookup.
/// </summary>
/// <param name="DeclarationsParsed">The number of declarations found in the parsed file.</param>
/// <param name="VerifiedDeclarationCount">The number of clean declarations eligible for resolution.</param>
/// <param name="Summary">A concise file and language summary for progress. Cannot be <see langword="null" />.</param>
/// <param name="SkipReason">A short skip reason, or <see langword="null" /> when the file was parsed.</param>
public sealed record SymbolIndexDiagnostics(
    int DeclarationsParsed,
    int VerifiedDeclarationCount,
    string Summary,
    string? SkipReason);
