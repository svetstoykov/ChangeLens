using System.Text.RegularExpressions;

namespace ChangeLens.Core.Analysis.Publication.Helpers;

/// <summary>
///     Provides deterministic cleanup for published reading-model prose.
/// </summary>
internal static partial class ReadingProseSanitizer
{
    /// <summary>
    ///     Removes raw parenthesized internal evidence node-identifier lists such as <c>(n015, n018)</c> from published prose.
    /// </summary>
    /// <param name="text">The prose text to clean. Cannot be <see langword="null" />.</param>
    /// <returns>The cleaned prose text with internal node-identifier parentheticals removed and surrounding punctuation normalized.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text" /> is <see langword="null" />.</exception>
    internal static string StripInternalNodeIds(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!text.Contains('(', StringComparison.Ordinal))
        {
            return text;
        }

        var withoutIds = ParenthesizedNodeIdsRegex().Replace(text, string.Empty);
        var fixedPunctuation = SpaceBeforePunctuationRegex().Replace(withoutIds, "$1");
        return RepeatedSpacesRegex().Replace(fixedPunctuation, " ").Trim();
    }

    [GeneratedRegex(@"\s*\(\s*n\d{2,}(?:\s*(?:,|–|-|to)\s*n\d{2,})*\s*\)", RegexOptions.IgnoreCase, 100)]
    private static partial Regex ParenthesizedNodeIdsRegex();

    [GeneratedRegex(@"\s+([.,;:!?])", RegexOptions.None, 100)]
    private static partial Regex SpaceBeforePunctuationRegex();

    [GeneratedRegex(@"[ \t]{2,}", RegexOptions.None, 100)]
    private static partial Regex RepeatedSpacesRegex();
}
