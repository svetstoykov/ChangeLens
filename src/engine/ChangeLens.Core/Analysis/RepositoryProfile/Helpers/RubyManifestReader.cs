using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared Ruby facts from Bundler and gemspec manifests.
/// </summary>
internal static class RubyManifestReader
{
    /// <summary>
    ///     Reads one Ruby manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>Always <see langword="null" /> because Ruby manifests need no structural parse.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var inBlockComment = false;
        foreach (var rawLine in text.Split('\n'))
        {
            if (inBlockComment)
            {
                inBlockComment = !rawLine.StartsWith("=end", StringComparison.Ordinal);
                continue;
            }

            if (rawLine.StartsWith("=begin", StringComparison.Ordinal))
            {
                inBlockComment = true;
                continue;
            }

            var line = StripComment(rawLine).Trim();
            var codeEnd = line.IndexOfAny(['"', '\'']);
            var code = codeEnd < 0 ? line : line[..codeEnd];
            if (code.StartsWith("ruby ", StringComparison.Ordinal)
                || code.TrimStart().StartsWith("required_ruby_version", StringComparison.Ordinal)
                || code.Contains(".required_ruby_version", StringComparison.Ordinal))
            {
                var version = QuotedValues(line).FirstOrDefault();
                if (version is not null)
                {
                    AddRubyVersion(version, facts);
                }
            }

            var isDependency = code.StartsWith("gem ", StringComparison.Ordinal)
                || code.Contains("add_dependency", StringComparison.Ordinal)
                || code.Contains("add_development_dependency", StringComparison.Ordinal);
            if (isDependency)
            {
                var package = QuotedValues(line).FirstOrDefault();
                if (package is not null)
                {
                    AddPackage(package, facts);
                }
            }
        }

        return null;
    }

    private static void AddRubyVersion(string value, EcosystemFactsBuilder facts)
    {
        var version = new string(value.SkipWhile(character => !char.IsAsciiDigit(character))
            .TakeWhile(character => char.IsAsciiDigit(character) || character == '.')
            .ToArray());
        if (version.Length > 0)
        {
            facts.AddRuntime($"Ruby {version}");
        }
    }

    private static void AddPackage(string package, EcosystemFactsBuilder facts)
    {
        facts.AddPackage(package);
        if (package.Equals("rails", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.RailsFrameworkName);
        }
        else if (package.Equals("sinatra", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.SinatraFrameworkName);
        }
        else if (package.Equals("hanami", StringComparison.OrdinalIgnoreCase)
                 || package.StartsWith("hanami-", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.HanamiFrameworkName);
        }
        else if (package.StartsWith("rspec", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.RSpecFrameworkName);
        }
        else if (package.Equals("minitest", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.MinitestFrameworkName);
        }
    }

    private static string StripComment(string line)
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
