using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Models;

namespace ChangeLens.Core.Analysis.Symbols.Helpers;

/// <summary>Finds explicit targets and recipes with the line spans of their declarations and bodies.</summary>
internal static class BuildRecipeSymbolReader
{
    internal static IEnumerable<DeclaredSymbol> Read(string text, bool just, CancellationToken cancellationToken)
    {
        using var reader = new StringReader(text);
        List<string> names = [];
        var lineNumber = 0;
        var start = 0;
        var end = 0;
        var continued = false;
        while (reader.ReadLine() is { } line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lineNumber++;
            if (continued || (names.Count > 0 && IsBodyLine(line, just)))
            {
                end = lineNumber;
                continued = line.EndsWith('\\');
                continue;
            }

            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            foreach (var name in names)
            {
                yield return new DeclaredSymbol(name, null, SymbolKind.Function, start, end, false);
            }

            names = ReadNames(line, just);
            start = end = lineNumber;
            continued = line.EndsWith('\\');
        }

        foreach (var name in names)
        {
            yield return new DeclaredSymbol(name, null, SymbolKind.Function, start, end, false);
        }
    }

    private static bool IsBodyLine(string line, bool just) =>
        line.Length > 0 && (line[0] == '\t' || (just && line[0] == ' ' && !string.IsNullOrWhiteSpace(line)));

    private static List<string> ReadNames(string line, bool just)
    {
        var colon = line.IndexOf(':');
        if (colon < 1 || char.IsWhiteSpace(line[0]) || line.AsSpan(colon + 1).StartsWith("=") || line.AsSpan(colon + 1).StartsWith(":="))
        {
            return [];
        }

        var header = line[..colon];
        if (!just && (header.Contains('=') || header.Contains('#')))
        {
            return [];
        }

        var words = header.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (just)
        {
            var name = words.FirstOrDefault()?.TrimStart('@');
            return name is { Length: > 0 } && (char.IsLetter(name[0]) || name[0] == '_')
                && name.All(character => char.IsLetterOrDigit(character) || character is '_' or '-')
                ? [name]
                : [];
        }

        return [.. words.Where(word => word != BuildRecipeSyntax.MakePhony && !word.Contains('%') && !word.Contains('$'))];
    }
}
