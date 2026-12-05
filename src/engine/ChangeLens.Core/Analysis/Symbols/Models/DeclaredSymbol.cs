namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents one declared symbol with its clean source span.
/// </summary>
/// <param name="Name">The normalized declaration name. Cannot be <see langword="null" />.</param>
/// <param name="ContainerName">The enclosing class, struct, trait, or module name, or <see langword="null" />.</param>
/// <param name="Kind">The language-neutral symbol kind.</param>
/// <param name="StartLine">The first source line, 1-based.</param>
/// <param name="EndLine">The last source line, 1-based.</param>
/// <param name="HasSyntaxError">Whether the declaration overlaps a syntax-error or missing node.</param>
public sealed record DeclaredSymbol(
    string Name,
    string? ContainerName,
    SymbolKind Kind,
    int StartLine,
    int EndLine,
    bool HasSyntaxError);
