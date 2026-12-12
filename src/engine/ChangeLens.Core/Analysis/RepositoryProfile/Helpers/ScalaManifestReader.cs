using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared Scala facts from sbt build manifests.
/// </summary>
internal static class ScalaManifestReader
{
    /// <summary>
    ///     Reads one sbt build file and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>Always <see langword="null" /> because the sbt format needs no structural parse.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var inBlockComment = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = StripComments(rawLine, ref inBlockComment).Trim();
            var code = StripQuotedText(line);
            if (code.Contains("scalaVersion", StringComparison.Ordinal))
            {
                foreach (var value in QuotedValues(line))
                {
                    facts.AddRuntime($"Scala {value.Value}");
                }
            }

            if (!code.Contains("libraryDependencies", StringComparison.Ordinal) && !code.Contains('%'))
            {
                continue;
            }

            AddDependencies(line, facts);
        }

        return null;
    }

    private static void AddDependency(string group, string artifact, string? version, EcosystemFactsBuilder facts)
    {
        facts.AddPackage($"{group}:{artifact}");
        if (artifact.Equals("scala-library", StringComparison.OrdinalIgnoreCase) && version is not null)
        {
            var scalaVersion = new string(version.TakeWhile(character => char.IsAsciiDigit(character) || character == '.').ToArray());
            if (scalaVersion.Length > 0)
            {
                facts.AddRuntime($"Scala {scalaVersion}");
            }
        }

        var combined = $"{group}:{artifact}";
        if (combined.Contains("akka", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.AkkaFrameworkName);
        }
        else if (combined.Contains("pekko", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.PekkoFrameworkName);
        }
        else if (artifact.Equals("play", StringComparison.OrdinalIgnoreCase)
                 || group.Equals("com.typesafe.play", StringComparison.OrdinalIgnoreCase)
                 || group.Contains("playframework", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.PlayFrameworkName);
        }
        else if (artifact.StartsWith("http4s-", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.Http4sFrameworkName);
        }
        else if (artifact.StartsWith("zio", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.ZioFrameworkName);
        }
        else if (artifact.StartsWith("cats-effect", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.CatsEffectFrameworkName);
        }

        if (artifact.StartsWith("scalatest", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.ScalaTestFrameworkName);
        }
        else if (artifact.Equals("munit", StringComparison.OrdinalIgnoreCase)
                 || artifact.StartsWith("munit-", StringComparison.OrdinalIgnoreCase)
                 || artifact.StartsWith("munit_", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.MUnitFrameworkName);
        }
    }

    private static void AddDependencies(string line, EcosystemFactsBuilder facts)
    {
        var values = QuotedValues(line);
        for (var index = 0; index + 1 < values.Count;)
        {
            var groupEnd = values[index].End;
            var artifactStart = values[index + 1].Start;
            if (!line[groupEnd..artifactStart].Contains('%'))
            {
                index++;
                continue;
            }

            string? version = null;
            if (index + 2 < values.Count)
            {
                var artifactEnd = values[index + 1].End;
                var versionStart = values[index + 2].Start;
                var separator = line[artifactEnd..versionStart];
                if (separator.Contains('%') && !separator.Contains(','))
                {
                    version = values[index + 2].Value;
                }
            }

            AddDependency(values[index].Value, values[index + 1].Value, version, facts);
            var consumedStrings = version is null ? 2 : 3;
            index += consumedStrings;
        }
    }

    private static List<(string Value, int Start, int End)> QuotedValues(string line)
    {
        var values = new List<(string Value, int Start, int End)>();
        var quote = '\0';
        var start = -1;
        for (var index = 0; index < line.Length; index++)
        {
            if (quote != '\0' && line[index] == '\\' && index + 1 < line.Length)
            {
                index++;
                continue;
            }

            if (quote == '\0' && line[index] is '"' or '\'')
            {
                quote = line[index];
                start = index + 1;
            }
            else if (quote != '\0' && line[index] == quote)
            {
                values.Add((line[start..index], start, index));
                quote = '\0';
            }
        }

        return values;
    }

    private static string StripComments(string line, ref bool inBlockComment)
    {
        var result = new System.Text.StringBuilder(line.Length);
        var quote = '\0';
        for (var index = 0; index < line.Length; index++)
        {
            if (inBlockComment)
            {
                var end = line.IndexOf("*/", index, StringComparison.Ordinal);
                if (end < 0)
                {
                    return result.ToString();
                }

                inBlockComment = false;
                index = end + 1;
                continue;
            }

            if (quote != '\0')
            {
                result.Append(line[index]);
                if (line[index] == '\\' && index + 1 < line.Length)
                {
                    result.Append(line[++index]);
                }
                else if (line[index] == quote)
                {
                    quote = '\0';
                }
            }
            else if (line[index] is '"' or '\'')
            {
                quote = line[index];
                result.Append(line[index]);
            }
            else if (line[index] == '/' && index + 1 < line.Length && line[index + 1] == '/')
            {
                return result.ToString();
            }
            else if (line[index] == '/' && index + 1 < line.Length && line[index + 1] == '*')
            {
                inBlockComment = true;
                index++;
            }
            else
            {
                result.Append(line[index]);
            }
        }

        return result.ToString();
    }

    private static string StripQuotedText(string line)
    {
        var result = new System.Text.StringBuilder(line.Length);
        var quote = '\0';
        for (var index = 0; index < line.Length; index++)
        {
            if (quote != '\0' && line[index] == '\\' && index + 1 < line.Length)
            {
                result.Append("  ");
                index++;
            }
            else if (quote == '\0' && line[index] is '"' or '\'')
            {
                quote = line[index];
                result.Append(' ');
            }
            else if (quote != '\0' && line[index] == quote)
            {
                quote = '\0';
                result.Append(' ');
            }
            else
            {
                result.Append(quote == '\0' ? line[index] : ' ');
            }
        }

        return result.ToString();
    }
}
