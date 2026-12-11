using System.Text.Json;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared PHP facts from Composer manifests.
/// </summary>
internal static class PhpManifestReader
{
    /// <summary>
    ///     Reads one Composer manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>A short skip reason when the manifest could not be parsed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        try
        {
            using var document = JsonDocument.Parse(text.TrimStart('\uFEFF'));
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return "invalid Composer manifest";
            }

            ReadDependencies(root, "require", facts, true);
            ReadDependencies(root, "require-dev", facts, false);
            if (root.TryGetProperty("config", out var config)
                && config.ValueKind == JsonValueKind.Object
                && config.TryGetProperty("platform", out var platform)
                && platform.ValueKind == JsonValueKind.Object
                && platform.TryGetProperty("php", out var phpVersion)
                && phpVersion.ValueKind == JsonValueKind.String)
            {
                AddPhpVersion(phpVersion.GetString()!, facts);
            }
        }
        catch (JsonException)
        {
            return "malformed Composer manifest";
        }

        return null;
    }

    private static void ReadDependencies(JsonElement root, string section, EcosystemFactsBuilder facts, bool includeRuntime)
    {
        if (!root.TryGetProperty(section, out var dependencies) || dependencies.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var dependency in dependencies.EnumerateObject())
        {
            var package = dependency.Name.Trim();
            if (package.Equals("php", StringComparison.OrdinalIgnoreCase))
            {
                if (includeRuntime && dependency.Value.ValueKind == JsonValueKind.String)
                {
                    AddPhpVersion(dependency.Value.GetString()!, facts);
                }

                continue;
            }

            facts.AddPackage(package);
            AddFramework(package, facts);
        }
    }

    private static void AddPhpVersion(string value, EcosystemFactsBuilder facts)
    {
        var version = new string(value.SkipWhile(character => !char.IsAsciiDigit(character))
            .TakeWhile(character => char.IsAsciiDigit(character) || character == '.')
            .ToArray());
        if (version.Length > 0)
        {
            facts.AddRuntime($"PHP {version}");
        }
    }

    private static void AddFramework(string package, EcosystemFactsBuilder facts)
    {
        if (package.Equals("laravel/framework", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.LaravelFrameworkName);
        }
        else if (package.Equals("symfony/framework-bundle", StringComparison.OrdinalIgnoreCase)
                 || package.StartsWith("symfony/", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.SymfonyFrameworkName);
        }
        else if (package.Equals("phpunit/phpunit", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.PhpUnitFrameworkName);
        }
        else if (package.StartsWith("pestphp/", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.PestFrameworkName);
        }
    }
}
