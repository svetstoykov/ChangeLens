using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Helpers;
using System.Text.Json;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared C and C++ facts from build and dependency manifests.
/// </summary>
internal static class CppManifestReader
{
    /// <summary>
    ///     Reads one C or C++ manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>A short skip reason when the manifest could not be parsed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var fileName = RepositoryManifestPathRules.FileName(path);
        if (ManifestPathRules.KnownEcosystem(path) == ManifestEcosystems.Make)
        {
            return null;
        }

        if (fileName.Equals(RepositoryProfileConstants.VcpkgManifestFileName, StringComparison.OrdinalIgnoreCase))
        {
            return ReadVcpkg(text, facts);
        }
        else if (fileName.Equals(RepositoryProfileConstants.ConanTextManifestFileName, StringComparison.OrdinalIgnoreCase))
        {
            ReadConanText(text, facts);
        }
        else if (fileName.Equals(RepositoryProfileConstants.ConanPythonManifestFileName, StringComparison.OrdinalIgnoreCase))
        {
            ReadConanPython(text, facts);
        }
        else if (fileName.Equals(RepositoryProfileConstants.MesonBuildFileName, StringComparison.OrdinalIgnoreCase))
        {
            ReadMeson(text, facts);
        }
        else
        {
            ReadCMake(text, facts);
        }

        return null;
    }

    private static void ReadCMake(string text, EcosystemFactsBuilder facts)
    {
        foreach (var (name, arguments) in FindCalls(text))
        {
            if (name.Equals("project", StringComparison.OrdinalIgnoreCase))
            {
                var languages = ValueAfter(arguments, "LANGUAGES");
                var selectedLanguages = languages.Count > 0 ? languages : arguments.Skip(1).Where(IsLanguage).ToList();
                foreach (var language in selectedLanguages.Where(IsLanguage))
                {
                    facts.AddRuntime(NormalizeLanguage(language));
                }
            }

            if (name.Equals("set", StringComparison.OrdinalIgnoreCase) && arguments.Count > 1)
            {
                var variable = arguments[0];
                if (variable.Equals("CMAKE_C_STANDARD", StringComparison.OrdinalIgnoreCase)
                    || variable.Equals("CMAKE_CXX_STANDARD", StringComparison.OrdinalIgnoreCase))
                {
                    var language = variable.Equals("CMAKE_CXX_STANDARD", StringComparison.OrdinalIgnoreCase) ? "C++" : "C";
                    facts.AddRuntime($"{language} {arguments[1]}");
                }
            }

            if ((name.Equals("find_package", StringComparison.OrdinalIgnoreCase)
                || name.Equals("FetchContent_Declare", StringComparison.OrdinalIgnoreCase)) && arguments.Count > 0)
            {
                AddCppPackage(arguments[0], facts);
            }

            if (name.Equals("enable_testing", StringComparison.OrdinalIgnoreCase)
                || name.Equals("add_test", StringComparison.OrdinalIgnoreCase))
            {
                facts.AddTestFramework(RepositoryProfileConstants.CTestFrameworkName);
            }
        }
    }

    private static void ReadMeson(string text, EcosystemFactsBuilder facts)
    {
        foreach (var (name, arguments) in FindCalls(text))
        {
            if (name.Equals("project", StringComparison.OrdinalIgnoreCase) && arguments.Count > 1)
            {
                foreach (var language in arguments.Skip(1).TakeWhile(value =>
                    value is not "version" and not "default_options" and not "meson_version"))
                {
                    if (IsLanguage(language))
                    {
                        facts.AddRuntime(NormalizeLanguage(language));
                    }
                }
            }

            if (name.Equals("dependency", StringComparison.OrdinalIgnoreCase) && arguments.Count > 0)
            {
                AddCppPackage(arguments[0], facts);
            }
        }
    }

    private static string? ReadVcpkg(string text, EcosystemFactsBuilder facts)
    {
        try
        {
            using var document = JsonDocument.Parse(text.TrimStart('\uFEFF'));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return "invalid vcpkg manifest";
            }

            if (!document.RootElement.TryGetProperty("dependencies", out var dependencies)
                || dependencies.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var dependency in dependencies.EnumerateArray())
            {
                var name = dependency.ValueKind == JsonValueKind.String
                    ? dependency.GetString()
                    : dependency.ValueKind == JsonValueKind.Object
                        && dependency.TryGetProperty("name", out var nameElement)
                        && nameElement.ValueKind == JsonValueKind.String
                        ? nameElement.GetString()
                        : null;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    AddCppPackage(name, facts);
                }
            }
        }
        catch (JsonException)
        {
            return "malformed vcpkg manifest";
        }

        return null;
    }

    private static void ReadConanText(string text, EcosystemFactsBuilder facts)
    {
        var inRequires = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = StripHashComment(rawLine).Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                inRequires = line.Equals("[requires]", StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (inRequires && line.Length > 0 && !line.StartsWith('#'))
            {
                AddCppPackage(line.Split('/')[0], facts);
            }
        }
    }

    private static void ReadConanPython(string text, EcosystemFactsBuilder facts)
    {
        var inRequires = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = StripHashComment(rawLine).Trim();
            if (!inRequires)
            {
                var separator = line.IndexOf('=');
                if (separator <= 0 || !line[..separator].Trim().Equals("requires", StringComparison.Ordinal))
                {
                    continue;
                }

                inRequires = line[separator..].Contains('(') || line[separator..].Contains('[');
            }

            foreach (var value in QuotedValues(line))
            {
                AddCppPackage(value.Split('/')[0], facts);
            }

            if (inRequires && (line.Contains(')') || line.Contains(']')))
            {
                inRequires = false;
            }
        }
    }

    private static void AddCppPackage(string package, EcosystemFactsBuilder facts)
    {
        var name = package.Trim().Trim('"', '\'', ',', ')');
        if (name.Length == 0)
        {
            return;
        }

        facts.AddPackage(name);
        if (name.Equals("gtest", StringComparison.OrdinalIgnoreCase)
            || name.Equals("googletest", StringComparison.OrdinalIgnoreCase)
            || name.Equals("GTest", StringComparison.OrdinalIgnoreCase)
            || name.Equals("GoogleTest", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.GoogleTestFrameworkName);
        }
        else if (name.Contains("catch2", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.Catch2FrameworkName);
        }
        else if (name.Equals("unity", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.UnityFrameworkName);
        }
        else if (name.Equals("check", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.CheckFrameworkName);
        }
    }

    private static List<(string Name, List<string> Arguments)> FindCalls(string text)
    {
        var calls = new List<(string Name, List<string> Arguments)>();
        for (var index = 0; index < text.Length;)
        {
            if (text[index] == '#')
            {
                index = SkipHashComment(text, index);
                continue;
            }

            if (text[index] is '"' or '\'')
            {
                index = SkipQuoted(text, index);
                continue;
            }

            if (!char.IsAsciiLetter(text[index]) && text[index] != '_')
            {
                index++;
                continue;
            }

            var start = index++;
            while (index < text.Length && (char.IsAsciiLetterOrDigit(text[index]) || text[index] == '_'))
            {
                index++;
            }

            var name = text[start..index];
            var open = index;
            while (open < text.Length && char.IsWhiteSpace(text[open]))
            {
                open++;
            }

            if (open >= text.Length || text[open] != '(')
            {
                continue;
            }

            var close = FindClosingParenthesis(text, open);
            if (close < 0)
            {
                continue;
            }

            calls.Add((name, SplitArguments(text[(open + 1)..close])));
            index = close + 1;
        }

        return calls;
    }

    private static int FindClosingParenthesis(string text, int open)
    {
        var depth = 1;
        for (var index = open + 1; index < text.Length; index++)
        {
            if (text[index] == '#')
            {
                index = SkipHashComment(text, index) - 1;
            }
            else if (text[index] is '"' or '\'')
            {
                index = SkipQuoted(text, index) - 1;
            }
            else if (text[index] == '(')
            {
                depth++;
            }
            else if (text[index] == ')' && --depth == 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static int SkipQuoted(string text, int start)
    {
        var quote = text[start];
        for (var index = start + 1; index < text.Length; index++)
        {
            if (text[index] == '\\' && index + 1 < text.Length)
            {
                index++;
            }
            else if (text[index] == quote)
            {
                return index + 1;
            }
        }

        return text.Length;
    }

    private static List<string> SplitArguments(string text)
    {
        var arguments = new List<string>();
        var token = new System.Text.StringBuilder();
        var quote = '\0';
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (quote == '\0' && character == '#')
            {
                AddArgument(token, arguments);
                index = SkipHashComment(text, index) - 1;
                continue;
            }

            if (quote == '\0' && character is '"' or '\'')
            {
                quote = character;
            }
            else if (quote != '\0' && character == quote)
            {
                quote = '\0';
            }
            else if (quote == '\0' && (character == ',' || char.IsWhiteSpace(character)))
            {
                AddArgument(token, arguments);
            }
            else if (character != '\\' || quote != '\0')
            {
                token.Append(character);
            }
        }

        AddArgument(token, arguments);
        return arguments;
    }

    private static void AddArgument(System.Text.StringBuilder token, ICollection<string> arguments)
    {
        if (token.Length > 0)
        {
            arguments.Add(token.ToString());
            token.Clear();
        }
    }

    private static List<string> ValueAfter(IReadOnlyList<string> values, string keyword)
    {
        var index = -1;
        for (var valueIndex = 0; valueIndex < values.Count; valueIndex++)
        {
            if (values[valueIndex].Equals(keyword, StringComparison.OrdinalIgnoreCase))
            {
                index = valueIndex;
                break;
            }
        }

        return index < 0 ? [] : values.Skip(index + 1).ToList();
    }

    private static bool IsLanguage(string value) => value.Equals("C", StringComparison.OrdinalIgnoreCase)
        || value.Equals("CXX", StringComparison.OrdinalIgnoreCase)
        || value.Equals("cpp", StringComparison.OrdinalIgnoreCase)
        || value.Equals("C++", StringComparison.OrdinalIgnoreCase);

    private static string NormalizeLanguage(string language) =>
        language.Equals("C", StringComparison.OrdinalIgnoreCase) ? "C" : "C++";

    private static string StripHashComment(string line)
    {
        var quote = '\0';
        for (var index = 0; index < line.Length; index++)
        {
            if (quote == '\0' && line[index] is '"' or '\'')
            {
                quote = line[index];
            }
            else if (quote != '\0' && line[index] == quote)
            {
                quote = '\0';
            }
            else if (quote == '\0' && line[index] == '#')
            {
                return line[..index];
            }
        }

        return line;
    }

    private static int SkipHashComment(string text, int start)
    {
        var bracket = start + 1;
        if (bracket < text.Length && text[bracket] == '[')
        {
            bracket++;
            while (bracket < text.Length && text[bracket] == '=')
            {
                bracket++;
            }

            if (bracket < text.Length && text[bracket] == '[')
            {
                var equals = text.AsSpan(start + 2, bracket - start - 2).ToString();
                var terminator = "]" + equals + "]";
                var close = text.IndexOf(terminator, bracket + 1, StringComparison.Ordinal);
                return close < 0 ? text.Length : close + terminator.Length;
            }
        }

        var newline = text.IndexOf('\n', start);
        return newline < 0 ? text.Length : newline;
    }

    private static List<string> QuotedValues(string line)
    {
        var values = new List<string>();
        var quote = '\0';
        var start = -1;
        for (var index = 0; index < line.Length; index++)
        {
            if (quote == '\0' && line[index] is '"' or '\'')
            {
                quote = line[index];
                start = index + 1;
            }
            else if (quote != '\0' && line[index] == quote)
            {
                values.Add(line[start..index]);
                quote = '\0';
            }
        }

        return values;
    }
}
