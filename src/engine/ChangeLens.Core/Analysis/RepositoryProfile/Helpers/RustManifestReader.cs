namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared facts from Rust package manifests.
/// </summary>
internal static class RustManifestReader
{
    /// <summary>
    ///     Reads one Rust manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>Always <see langword="null" /> because the Rust manifest format needs no structural parse.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var section = string.Empty;
        var declaresDevelopmentDependency = false;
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
                continue;
            }

            if (section == "[package]" && line.StartsWith("edition", StringComparison.Ordinal))
            {
                AddQuoted(line, facts);
                continue;
            }

            if (!IsDependencySection(section))
            {
                continue;
            }

            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var name = line[..separator].Trim().Trim('"', '\'');
            if (name.Length == 0)
            {
                continue;
            }

            facts.AddPackage(name);
            ManifestFrameworkRules.AddRustFrameworks(name, facts);
            if (section.Contains("dev-dependencies", StringComparison.Ordinal))
            {
                declaresDevelopmentDependency = true;
            }
        }

        if (declaresDevelopmentDependency)
        {
            facts.AddTestFramework("built-in");
        }

        return null;
    }

    private static bool IsDependencySection(string section) =>
        section is "[dependencies]" or "[dev-dependencies]" or "[build-dependencies]" or "[workspace.dependencies]"
        || (section.StartsWith("[target.", StringComparison.Ordinal)
            && (section.EndsWith(".dependencies]", StringComparison.Ordinal)
                || section.EndsWith(".dev-dependencies]", StringComparison.Ordinal)));

    private static void AddQuoted(string line, EcosystemFactsBuilder facts)
    {
        var start = line.IndexOf('"');
        var end = line.LastIndexOf('"');
        if (start >= 0 && end > start)
        {
            facts.AddRuntime(line[(start + 1)..end]);
        }
    }
}
