using System.Globalization;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.RepositoryProfile.Models;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Builds the concise progress summary from detected ecosystem facts.
/// </summary>
internal static class RepositoryProfileStackSummary
{
    private const int MaximumParts = 10;

    /// <summary>
    ///     Builds a short comma-separated stack summary such as <c>.NET 10, xUnit, TypeScript, React</c>.
    /// </summary>
    /// <param name="ecosystems">The detected ecosystems in stable order. Cannot be <see langword="null" />.</param>
    /// <returns>The concise stack summary, or an empty string when no ecosystem was detected.</returns>
    internal static string Build(IReadOnlyList<RepositoryEcosystemProfile> ecosystems)
    {
        var parts = new List<string>();
        foreach (var ecosystem in ecosystems)
        {
            switch (ecosystem.Name)
            {
                case RepositoryProfileConstants.DotnetEcosystemName:
                case RepositoryProfileConstants.FSharpEcosystemName:
                case RepositoryProfileConstants.MixedDotnetEcosystemName:
                    AddDotnet(ecosystem, parts);
                    break;
                case RepositoryProfileConstants.NodeEcosystemName:
                    AddIfPresent(ecosystem.Runtimes.FirstOrDefault(), parts);
                    AddAll(ecosystem.Frameworks, parts);
                    break;
                case RepositoryProfileConstants.PythonEcosystemName:
                    parts.Add("Python");
                    AddAll(ecosystem.Frameworks, parts);
                    AddAll(ecosystem.TestFrameworks, parts);
                    break;
                case RepositoryProfileConstants.GoEcosystemName:
                    parts.Add("Go");
                    AddAll(ecosystem.Frameworks, parts);
                    break;
                case RepositoryProfileConstants.RustEcosystemName:
                    parts.Add("Rust");
                    AddAll(ecosystem.Frameworks, parts);
                    break;
                case RepositoryProfileConstants.KotlinEcosystemName:
                    AddIfPresent(ecosystem.Runtimes.FirstOrDefault(runtime =>
                        runtime.StartsWith($"{ecosystem.Name} ", StringComparison.Ordinal)) ?? ecosystem.Name, parts);
                    AddAll(ecosystem.Frameworks, parts);
                    AddAll(ecosystem.TestFrameworks, parts);
                    break;
                case RepositoryProfileConstants.PowerShellEcosystemName:
                    var runtime = ecosystem.Runtimes.FirstOrDefault();
                    AddIfPresent(runtime is null ? ecosystem.Name : $"{ecosystem.Name} {runtime}", parts);
                    AddAll(ecosystem.Frameworks, parts);
                    AddAll(ecosystem.TestFrameworks, parts);
                    break;
                case RepositoryProfileConstants.DockerEcosystemName:
                    parts.Add(ecosystem.Name);
                    AddAll(ecosystem.Runtimes, parts);
                    break;
            }
        }

        return string.Join(", ", parts.Take(MaximumParts));
    }

    private static void AddDotnet(RepositoryEcosystemProfile ecosystem, List<string> parts)
    {
        var runtime = ecosystem.Runtimes.FirstOrDefault();
        if (runtime is not null)
        {
            parts.Add(ShortDotnetRuntime(runtime));
        }

        AddAll(ecosystem.TestFrameworks, parts);
        AddAll(ecosystem.Frameworks, parts);
    }

    private static string ShortDotnetRuntime(string runtime)
    {
        if (runtime.StartsWith("net", StringComparison.OrdinalIgnoreCase)
            && decimal.TryParse(runtime[3..], NumberStyles.Number, CultureInfo.InvariantCulture, out _))
        {
            return $".NET {runtime[3..]}";
        }

        return runtime.StartsWith("netstandard", StringComparison.OrdinalIgnoreCase)
            ? $".NET Standard {runtime["netstandard".Length..]}"
            : runtime;
    }

    private static void AddAll(IReadOnlyList<string> values, List<string> parts)
    {
        foreach (var value in values)
        {
            AddIfPresent(value, parts);
        }
    }

    private static void AddIfPresent(string? value, List<string> parts)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add(value);
        }
    }
}
