namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents a citation whose enclosing symbol is requested.
/// </summary>
/// <param name="Path">The repository-relative cited path. Cannot be <see langword="null" />.</param>
/// <param name="Side">The captured side to parse.</param>
/// <param name="StartLine">The citation start line, 1-based.</param>
/// <param name="FocusLine">The primary focus line, 1-based, or <see langword="null" /> to use the start line.</param>
public sealed record SymbolCitation(
    string Path,
    SymbolSide Side,
    int StartLine,
    int? FocusLine);
