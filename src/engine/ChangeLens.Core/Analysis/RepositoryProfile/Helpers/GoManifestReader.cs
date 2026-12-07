namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared facts from Go module manifests.
/// </summary>
internal static class GoManifestReader
{
    /// <summary>
    ///     Reads one Go module manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>Always <see langword="null" /> because the Go module format needs no structural parse.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var inRequireBlock = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("module ", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("go ", StringComparison.Ordinal))
            {
                facts.AddRuntime(line["go ".Length..].Trim());
                continue;
            }

            if (line.StartsWith("require", StringComparison.Ordinal) && line.EndsWith('('))
            {
                inRequireBlock = true;
                continue;
            }

            if (inRequireBlock && line.StartsWith(')'))
            {
                inRequireBlock = false;
                continue;
            }

            if (inRequireBlock || line.StartsWith("require ", StringComparison.Ordinal))
            {
                var fields = line.StartsWith("require ", StringComparison.Ordinal)
                    ? line["require ".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    : line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length > 0)
                {
                    AddModule(fields[0], facts);
                }
            }
        }

        return null;
    }

    private static void AddModule(string modulePath, EcosystemFactsBuilder facts)
    {
        var name = ManifestFrameworkRules.LastModuleSegment(modulePath);
        facts.AddPackage(name);
        ManifestFrameworkRules.AddGoFrameworks(modulePath, facts);
    }
}
