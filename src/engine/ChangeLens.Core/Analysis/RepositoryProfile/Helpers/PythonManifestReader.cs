using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared facts from Python project, requirement, and setup manifests.
/// </summary>
internal static class PythonManifestReader
{
    private static readonly HashSet<string> PoetryDependencySections = new(StringComparer.Ordinal)
    {
        "[tool.poetry.dependencies]",
        "[tool.poetry.dev-dependencies]",
    };

    /// <summary>
    ///     Reads one Python manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>A short skip reason when the manifest could not be parsed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var fileName = RepositoryManifestPathRules.FileName(path);
        if (RepositoryManifestPathRules.IsPythonRequirementsFile(fileName))
        {
            foreach (var line in text.Split('\n'))
            {
                AddRequirement(line, facts);
            }

            return null;
        }

        if (fileName.Equals(RepositoryProfileConstants.PythonProjectFileName, StringComparison.OrdinalIgnoreCase))
        {
            ReadPyproject(text, facts);
            return null;
        }

        ReadSetupConfig(text, facts);
        return null;
    }

    private static void ReadPyproject(string text, EcosystemFactsBuilder facts)
    {
        var section = string.Empty;
        var inArray = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line;
                inArray = false;
                continue;
            }

            if (section == "[project]" && line.StartsWith("requires-python", StringComparison.Ordinal))
            {
                AddQuotedValue(line, facts);
                continue;
            }

            if (section == "[project]" && line.StartsWith("dependencies", StringComparison.Ordinal))
            {
                inArray = AddArrayLine(line, facts);
                continue;
            }

            if (section == "[build-system]" && line.StartsWith("requires", StringComparison.Ordinal))
            {
                inArray = AddArrayLine(line, facts);
                continue;
            }

            if (section is "[project.optional-dependencies]" or "[dependency-groups]")
            {
                AddQuotedValues(line, facts);
                continue;
            }

            if (PoetryDependencySections.Contains(section) || section.EndsWith(".dependencies]", StringComparison.Ordinal))
            {
                if (inArray)
                {
                    inArray = AddArrayLine(line, facts);
                    continue;
                }

                AddPoetryDependency(line, facts);
                continue;
            }

            if (inArray)
            {
                inArray = AddArrayLine(line, facts);
            }
        }
    }

    private static void ReadSetupConfig(string text, EcosystemFactsBuilder facts)
    {
        var section = string.Empty;
        var inRequirements = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line;
                inRequirements = false;
                continue;
            }

            if (section == "[options]"
                && (line.StartsWith("install_requires", StringComparison.Ordinal)
                    || line.StartsWith("tests_require", StringComparison.Ordinal)))
            {
                inRequirements = true;
                continue;
            }

            if (section == "[options]" && inRequirements && char.IsWhiteSpace(rawLine[0]))
            {
                AddRequirement(line, facts);
                continue;
            }

            inRequirements = false;
            if (section == "[options.extras_require]" && line.Contains('=', StringComparison.Ordinal))
            {
                foreach (var value in line[(line.IndexOf('=') + 1)..].Split(','))
                {
                    AddRequirement(value, facts);
                }
            }
        }
    }

    private static bool AddArrayLine(string line, EcosystemFactsBuilder facts)
    {
        AddQuotedValues(line, facts);
        return !line.Contains(']', StringComparison.Ordinal);
    }

    private static void AddPoetryDependency(string line, EcosystemFactsBuilder facts)
    {
        var separator = line.IndexOf('=');
        if (separator <= 0)
        {
            return;
        }

        var name = line[..separator].Trim().Trim('"', '\'');
        if (name.Equals("python", StringComparison.OrdinalIgnoreCase))
        {
            AddQuotedValue(line, facts);
            return;
        }

        AddPackage(name, facts);
    }

    private static void AddQuotedValue(string line, EcosystemFactsBuilder facts)
    {
        var values = QuotedValues(line);
        if (values.Count > 0)
        {
            facts.AddRuntime(values[0]);
        }
    }

    private static void AddQuotedValues(string line, EcosystemFactsBuilder facts)
    {
        foreach (var value in QuotedValues(line))
        {
            AddRequirement(value, facts);
        }
    }

    private static void AddRequirement(string line, EcosystemFactsBuilder facts)
    {
        var package = ManifestFrameworkRules.PackageNameFromRequirement(line);
        if (package is not null)
        {
            AddPackage(package, facts);
        }
    }

    private static void AddPackage(string package, EcosystemFactsBuilder facts)
    {
        facts.AddPackage(package);
        ManifestFrameworkRules.AddPythonFrameworks(package, facts);
    }

    private static List<string> QuotedValues(string line)
    {
        var values = new List<string>();
        var quote = '\0';
        var start = -1;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (quote == '\0' && (character == '"' || character == '\''))
            {
                quote = character;
                start = index + 1;
            }
            else if (quote != '\0' && character == quote)
            {
                values.Add(line[start..index]);
                quote = '\0';
            }
        }

        return values;
    }
}
