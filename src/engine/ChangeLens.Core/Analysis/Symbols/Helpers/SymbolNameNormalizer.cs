namespace ChangeLens.Core.Analysis.Symbols.Helpers;

/// <summary>
///     Normalizes declaration and reference names for deterministic matching.
/// </summary>
public static class SymbolNameNormalizer
{
    /// <summary>
    ///     Normalizes a name by trimming decoration, generic arity, and parameter text.
    /// </summary>
    /// <param name="name">The raw name text. Cannot be <see langword="null" />.</param>
    /// <returns>The normalized name, or an empty string when the input has no name text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name" /> is <see langword="null" />.</exception>
    public static string Normalize(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var normalized = name.Trim().Trim('`', '"', '\'', '(', ')');
        if (normalized.StartsWith('@'))
        {
            normalized = normalized[1..];
        }

        var generic = normalized.IndexOf('<');
        if (generic > 0)
        {
            normalized = normalized[..generic];
        }

        var call = normalized.IndexOf('(');
        return call > 0 ? normalized[..call].Trim() : normalized;
    }
}
