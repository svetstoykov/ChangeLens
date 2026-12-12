using System.Text;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared PowerShell facts from module manifests without evaluating them.
/// </summary>
internal static class PowerShellManifestReader
{
    private const string LiteralPrefix = "<string>";
    private const string DynamicToken = "<dynamic>";

    /// <summary>
    ///     Reads one PowerShell module manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>A short skip reason when the manifest could not be parsed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var tokens = Tokenize(text);
        var start = 0;
        SkipSeparators(tokens, ref start);
        if (start >= tokens.Count || tokens[start] != "@{")
        {
            return null;
        }

        foreach (var (name, value) in ReadTopLevelProperties(tokens, start + 1))
        {
            if (name.Equals(RepositoryProfileConstants.PowerShellVersionProperty, StringComparison.OrdinalIgnoreCase))
            {
                if (value.Count == 1 && TryLiteral(value[0], out var version) && version.Length > 0)
                {
                    facts.AddRuntime(version);
                }
            }
            else if (name.Equals(RepositoryProfileConstants.PowerShellRootModuleProperty, StringComparison.OrdinalIgnoreCase))
            {
                if (value.Count == 1 && TryLiteral(value[0], out var module) && module.Length > 0)
                {
                    facts.AddPackage(module);
                }
            }
            else if (name.Equals(RepositoryProfileConstants.PowerShellRequiredModulesProperty, StringComparison.OrdinalIgnoreCase))
            {
                foreach (var module in ReadRequiredModules(value))
                {
                    AddModule(module, facts);
                }
            }
        }

        return null;
    }

    private static List<(string Name, List<string> Value)> ReadTopLevelProperties(List<string> tokens, int start)
    {
        var properties = new List<(string Name, List<string> Value)>();
        var index = start;
        while (index < tokens.Count)
        {
            SkipSeparators(tokens, ref index);
            if (index >= tokens.Count || tokens[index] == "}")
            {
                break;
            }

            if (!TryLiteral(tokens[index], out var name) && !IsIdentifier(tokens[index]))
            {
                index = Math.Max(index + 1, SkipValue(tokens, index));
                continue;
            }

            name = IsIdentifier(tokens[index]) ? tokens[index] : name;
            if (index + 1 >= tokens.Count || tokens[index + 1] != "=")
            {
                index++;
                continue;
            }

            var valueStart = index + 2;
            var valueEnd = SkipValue(tokens, valueStart);
            properties.Add((name, tokens.GetRange(valueStart, valueEnd - valueStart)));
            index = valueEnd;
        }

        return properties;
    }

    private static int SkipValue(List<string> tokens, int index, bool stopAtComma = false)
    {
        var depth = 0;
        while (index < tokens.Count)
        {
            var token = tokens[index];
            if (depth == 0 && (token is ";" or "\n" or "}" || (stopAtComma && token == ",")))
            {
                return index;
            }

            if (token is "@{" or "@(" or "{" or "(" or "[")
            {
                depth++;
            }
            else if (token is "}" or ")" or "]")
            {
                if (depth == 0)
                {
                    return index;
                }

                depth--;
            }

            index++;
        }

        return index;
    }

    private static IEnumerable<string> ReadRequiredModules(List<string> value)
    {
        if (value.Count >= 2 && value[0] == "@(" && value[^1] == ")")
        {
            value = value.GetRange(1, value.Count - 2);
        }

        var index = 0;
        while (index < value.Count)
        {
            SkipSeparators(value, ref index);
            if (index >= value.Count)
            {
                yield break;
            }

            var end = SkipValue(value, index, stopAtComma: true);
            if (end == index + 1 && TryLiteral(value[index], out var literal))
            {
                yield return literal;
            }
            else if (end > index + 1 && value[index] == "@{" && value[end - 1] == "}")
            {
                foreach (var (name, field) in ReadTopLevelProperties(value, index + 1))
                {
                    if (name.Equals(RepositoryProfileConstants.PowerShellModuleNameProperty, StringComparison.OrdinalIgnoreCase)
                        && field.Count == 1 && TryLiteral(field[0], out var module))
                    {
                        yield return module;
                    }
                }
            }

            index = Math.Max(end, index + 1);
        }
    }

    private static void AddModule(string module, EcosystemFactsBuilder facts)
    {
        facts.AddPackage(module);
        if (module.Equals(RepositoryProfileConstants.PesterFrameworkName, StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.PesterFrameworkName);
        }
    }

    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        for (var index = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0; index < text.Length;)
        {
            var current = text[index];
            if (char.IsWhiteSpace(current))
            {
                if (current == '\n')
                {
                    tokens.Add("\n");
                }

                index++;
                continue;
            }

            if (current == '#')
            {
                while (index < text.Length && text[index] != '\n')
                {
                    index++;
                }

                continue;
            }

            if (current == '<' && index + 1 < text.Length && text[index + 1] == '#')
            {
                index += 2;
                while (index + 1 < text.Length && !(text[index] == '#' && text[index + 1] == '>'))
                {
                    index++;
                }

                index = Math.Min(text.Length, index + 2);
                continue;
            }

            if (current is '\'' or '"')
            {
                tokens.Add(ReadQuoted(text, ref index));
                continue;
            }

            if (current == '@' && index + 1 < text.Length && text[index + 1] is '{' or '(')
            {
                tokens.Add(text.Substring(index, 2));
                index += 2;
                continue;
            }

            if (char.IsAsciiLetter(current) || current == '_')
            {
                var start = index++;
                while (index < text.Length && (char.IsAsciiLetterOrDigit(text[index]) || text[index] is '_' or '-'))
                {
                    index++;
                }

                tokens.Add(text[start..index]);
                continue;
            }

            tokens.Add(current.ToString());
            index++;
        }

        return tokens;
    }

    private static string ReadQuoted(string text, ref int index)
    {
        var quote = text[index++];
        var value = new StringBuilder();
        var dynamic = false;
        while (index < text.Length)
        {
            var current = text[index++];
            if (current == quote)
            {
                if (index < text.Length && text[index] == quote)
                {
                    value.Append(quote);
                    index++;
                    continue;
                }

                return dynamic ? DynamicToken : LiteralPrefix + value;
            }

            if (quote == '"' && current == '`' && index < text.Length)
            {
                value.Append(text[index++]);
                continue;
            }

            if (quote == '"' && current == '$')
            {
                dynamic = true;
            }

            value.Append(current);
        }

        return DynamicToken;
    }

    private static bool TryLiteral(string token, out string value)
    {
        if (token.StartsWith(LiteralPrefix, StringComparison.Ordinal))
        {
            value = token[LiteralPrefix.Length..];
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static bool IsIdentifier(string token) =>
        token.Length > 0 && (char.IsAsciiLetter(token[0]) || token[0] == '_');

    private static void SkipSeparators(List<string> tokens, ref int index)
    {
        while (index < tokens.Count && tokens[index] is "," or ";" or "\n")
        {
            index++;
        }
    }
}
