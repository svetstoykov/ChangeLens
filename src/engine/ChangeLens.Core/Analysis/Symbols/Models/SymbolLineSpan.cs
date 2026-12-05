namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents an inclusive 1-based line span.
/// </summary>
/// <param name="StartLine">The first line, 1-based.</param>
/// <param name="EndLine">The last line, 1-based.</param>
public sealed record SymbolLineSpan(
    int StartLine,
    int EndLine)
{
    /// <summary>
    ///     Returns whether the span contains a 1-based line.
    /// </summary>
    /// <param name="line">The 1-based line to inspect.</param>
    /// <returns><see langword="true" /> when the line is inside the span.</returns>
    public bool Contains(int line) => line >= this.StartLine && line <= this.EndLine;
}
