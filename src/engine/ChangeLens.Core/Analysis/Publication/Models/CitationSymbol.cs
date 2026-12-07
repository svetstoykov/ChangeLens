using ChangeLens.Core.Analysis.Symbols.Models;

namespace ChangeLens.Core.Analysis.Publication.Models;

/// <summary>
///     Represents the innermost clean enclosing symbol resolved for one citation.
/// </summary>
/// <param name="ClaimId">The stable claim identifier. Cannot be <see langword="null" />.</param>
/// <param name="NodeId">The evidence node identifier. Cannot be <see langword="null" />.</param>
/// <param name="Name">The normalized declaration name. Cannot be <see langword="null" />.</param>
/// <param name="ContainerName">The enclosing type or module name, or <see langword="null" />.</param>
/// <param name="Kind">The language-neutral symbol kind.</param>
/// <param name="StartLine">The first source line, 1-based.</param>
/// <param name="EndLine">The last source line, 1-based.</param>
public sealed record CitationSymbol(
    string ClaimId,
    string NodeId,
    string Name,
    string? ContainerName,
    SymbolKind Kind,
    int StartLine,
    int EndLine);
