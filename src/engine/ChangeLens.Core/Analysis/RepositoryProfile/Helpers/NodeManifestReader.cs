using System.Text.Json;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared facts from Node package and TypeScript configuration manifests.
/// </summary>
internal static class NodeManifestReader
{
    private static readonly string[] DependencySections = ["dependencies", "devDependencies", "peerDependencies", "optionalDependencies"];

    /// <summary>
    ///     Reads one Node manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <param name="hasTypeScriptConfig">Whether the tree declares a TypeScript configuration file.</param>
    /// <returns>A short skip reason when the manifest could not be parsed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts, bool hasTypeScriptConfig)
    {
        facts.AddManifest(path);
        var fileName = RepositoryManifestPathRules.FileName(path);
        if (fileName.Equals(RepositoryProfileConstants.NodeTypeScriptConfigFileName, StringComparison.OrdinalIgnoreCase))
        {
            facts.AddRuntime("TypeScript");
            return null;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text.TrimStart('\uFEFF'));
        }
        catch (JsonException)
        {
            return "malformed package manifest";
        }

        using (document)
        {
            var root = document.RootElement;
            var declaresTypeScript = hasTypeScriptConfig;
            foreach (var section in DependencySections)
            {
                if (!root.TryGetProperty(section, out var dependencies) || dependencies.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (var dependency in dependencies.EnumerateObject())
                {
                    var name = dependency.Name.Trim();
                    facts.AddPackage(name);
                    ManifestFrameworkRules.AddNodeFrameworks(name, facts);
                    if (name.Equals("typescript", StringComparison.OrdinalIgnoreCase))
                    {
                        declaresTypeScript = true;
                    }
                }
            }

            facts.AddRuntime(declaresTypeScript ? "TypeScript" : "JavaScript");
        }

        return null;
    }
}
