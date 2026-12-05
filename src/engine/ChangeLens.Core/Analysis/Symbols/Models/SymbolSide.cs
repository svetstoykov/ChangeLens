namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Defines the captured side a symbol citation refers to.
/// </summary>
public enum SymbolSide
{
    /// <summary>
    ///     The merge-base side of the comparison.
    /// </summary>
    Before,

    /// <summary>
    ///     The HEAD side of the comparison.
    /// </summary>
    After,
}
