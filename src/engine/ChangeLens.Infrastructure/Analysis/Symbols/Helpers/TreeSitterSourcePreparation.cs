using System.Text.RegularExpressions;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Helpers;

/// <summary>Prepares syntax embedded in a source file while preserving its original line numbers.</summary>
internal static partial class TreeSitterSourcePreparation
{
    /// <summary>Defines the synthetic function name used for a Bats header.</summary>
    internal const string BatsFunctionName = "_bats";

    /// <summary>Prepares component scripts and test syntax for parsing.</summary>
    /// <param name="language">The grammar selector.</param>
    /// <param name="path">The repository-relative source path.</param>
    /// <param name="source">The original source text.</param>
    /// <returns>The parseable text and, for Bats, the original test names indexed by line.</returns>
    internal static (string Text, IReadOnlyDictionary<int, string>? BatsNames) Prepare(
        string language, string path, string source)
    {
        if (SymbolLanguageRules.IsComponent(language))
        {
            return (ComponentScriptText.Extract(source, language == SymbolLanguageIds.Astro), null);
        }

        if (language == SymbolLanguageIds.C && source.Contains("START_TEST", StringComparison.Ordinal))
        {
            // Check's trailing END_TEST marker has no equivalent token in a C function.
            return (CheckEndMarker().Replace(source, "       ;"), null);
        }

        if (language != SymbolLanguageIds.Bash || !path.EndsWith(".bats", StringComparison.OrdinalIgnoreCase))
        {
            return (source, null);
        }

        var names = new Dictionary<int, string>();
        var nextCharacter = 0;
        var line = 1;
        var text = BatsHeader().Replace(source, match =>
        {
            for (; nextCharacter < match.Index; nextCharacter++)
            {
                if (source[nextCharacter] == '\n')
                {
                    line++;
                }
            }

            var name = match.Groups["name"].Value;
            names.Add(line, name);
            return $"{match.Groups["indent"].Value}{BatsFunctionName}() {{";
        });
        return (text, names);
    }

    [GeneratedRegex("""^(?<indent>[ \t]*)@test[ \t]+(?:"(?<name>(?:\\[^\r\n]|[^"\\\r\n])*)"|'(?<name>[^'\r\n]*)')[ \t]*\{""",
        RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex BatsHeader();

    [GeneratedRegex(@"(?m)(?<=^[ \t]*|}[ \t]*)END_TEST(?=[ \t]*(?://[^\r\n]*|/\*[^\r\n]*\*/[ \t]*)?\r?$)",
        RegexOptions.CultureInvariant)]
    private static partial Regex CheckEndMarker();
}
