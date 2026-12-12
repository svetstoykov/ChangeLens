namespace ChangeLens.Infrastructure.Analysis.Symbols.Helpers;

/// <summary>Preserves script text and source lines from a single-file component.</summary>
internal static class ComponentScriptText
{
    /// <summary>Replaces component markup with whitespace while retaining script text.</summary>
    /// <param name="source">The original component text.</param>
    /// <param name="hasFrontmatter">Whether to include leading Astro frontmatter.</param>
    /// <returns>The script source with its original line positions.</returns>
    internal static string Extract(string source, bool hasFrontmatter)
    {
        var script = source.ToCharArray();
        for (var index = 0; index < script.Length; index++)
        {
            if (script[index] is not ('\r' or '\n'))
            {
                script[index] = ' ';
            }
        }

        var position = hasFrontmatter ? CopyFrontmatter(source, script) : 0;
        while (position < source.Length)
        {
            var start = source.IndexOf('<', position);
            if (start < 0 || start + 1 == source.Length)
            {
                break;
            }

            position = start + 1;
            if (source.AsSpan(position).StartsWith("!--", StringComparison.Ordinal))
            {
                var end = source.IndexOf("-->", position + 3, StringComparison.Ordinal);
                position = end < 0 ? source.Length : end + 3;
                continue;
            }

            if (!char.IsAsciiLetter(source[position]) && source[position] is not ('/' or '!'))
            {
                continue;
            }

            var openingEnd = FindTagEnd(source, position);
            if (openingEnd < 0)
            {
                break;
            }

            position = openingEnd + 1;
            var isScript = HasTagName(source, start + 1, "script");
            var isStyle = HasTagName(source, start + 1, "style");
            if ((!isScript && !isStyle) || source.AsSpan(start, openingEnd - start).TrimEnd().EndsWith("/"))
            {
                continue;
            }

            var close = FindClosingTag(source, position, isScript ? "script" : "style");
            if (close < 0)
            {
                break;
            }

            if (isScript)
            {
                source.AsSpan(position, close - position).CopyTo(script.AsSpan(position));
            }

            position = close + 2;
            var closingEnd = FindTagEnd(source, position);
            position = closingEnd < 0 ? source.Length : closingEnd + 1;
        }

        return new string(script);
    }

    private static int CopyFrontmatter(string source, char[] script)
    {
        var openingEnd = source.IndexOf('\n');
        if (openingEnd < 0 || !source.AsSpan(0, openingEnd).TrimStart('\uFEFF').Trim().SequenceEqual("---"))
        {
            return 0;
        }

        for (var lineStart = openingEnd + 1; lineStart < source.Length;)
        {
            var nextLine = source.IndexOf('\n', lineStart);
            var lineEnd = nextLine < 0 ? source.Length : nextLine;
            if (source.AsSpan(lineStart, lineEnd - lineStart).Trim().SequenceEqual("---"))
            {
                source.AsSpan(openingEnd + 1, lineStart - openingEnd - 1).CopyTo(script.AsSpan(openingEnd + 1));
                return nextLine < 0 ? source.Length : nextLine + 1;
            }

            lineStart = nextLine < 0 ? source.Length : nextLine + 1;
        }

        return source.Length;
    }

    private static int FindClosingTag(string source, int position, string name)
    {
        while ((position = source.IndexOf("</", position, StringComparison.Ordinal)) >= 0)
        {
            if (HasTagName(source, position + 2, name))
            {
                return position;
            }

            position += 2;
        }

        return -1;
    }

    private static bool HasTagName(string source, int start, string name)
    {
        var end = start + name.Length;
        return end < source.Length
            && source.AsSpan(start, name.Length).Equals(name, StringComparison.OrdinalIgnoreCase)
            && (char.IsWhiteSpace(source[end]) || source[end] is '>' or '/');
    }

    private static int FindTagEnd(string source, int start)
    {
        char quote = '\0';
        for (var index = start; index < source.Length; index++)
        {
            var character = source[index];
            if (quote != '\0')
            {
                if (character == quote)
                {
                    quote = '\0';
                }
            }
            else if (character is '\'' or '"')
            {
                quote = character;
            }
            else if (character == '>')
            {
                return index;
            }
        }

        return -1;
    }
}
