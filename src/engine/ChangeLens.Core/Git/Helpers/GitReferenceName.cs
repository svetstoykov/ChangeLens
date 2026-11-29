using System.Buffers;

namespace ChangeLens.Core.Git.Helpers;

/// <summary>
///     Validates the Git reference-name shape shared by every ref the engine accepts or parses.
/// </summary>
internal static class GitReferenceName
{
    private static readonly SearchValues<char> ForbiddenCharacters = SearchValues.Create(" ~^:?*[\\");

    /// <summary>
    ///     Determines whether a value has a well-formed reference-name shape, without checking its namespace.
    /// </summary>
    /// <remarks>
    ///     Every <c>/</c>-separated component is nonempty, does not begin with <c>.</c>, and does not end with
    ///     <c>.lock</c>. The whole name rejects control characters, the characters <c> ~^:?*[\</c>, the sequences
    ///     <c>..</c>, <c>//</c> and <c>@{</c>, and a trailing <c>/</c> or <c>.</c>.
    /// </remarks>
    /// <param name="value">The candidate reference name.</param>
    /// <returns><see langword="true" /> when the name has the accepted shape.</returns>
    internal static bool HasValidShape(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty
            || value[^1] is '/' or '.'
            || value.ContainsAny(ForbiddenCharacters)
            || value.Contains("..", StringComparison.Ordinal)
            || value.Contains("//", StringComparison.Ordinal)
            || value.Contains("@{", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in value)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }

        var remaining = value;
        while (!remaining.IsEmpty)
        {
            var separator = remaining.IndexOf('/');
            var component = separator < 0 ? remaining : remaining[..separator];
            if (component.IsEmpty || component[0] == '.' || component.EndsWith(".lock", StringComparison.Ordinal))
            {
                return false;
            }

            remaining = separator < 0 ? default : remaining[(separator + 1)..];
        }

        return true;
    }
}
