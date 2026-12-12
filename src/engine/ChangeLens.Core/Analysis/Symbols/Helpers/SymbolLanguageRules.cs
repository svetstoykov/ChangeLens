using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Helpers;
using ChangeLens.Core.Analysis.Symbols.Constants;

namespace ChangeLens.Core.Analysis.Symbols.Helpers;

/// <summary>
///     Maps repository paths to supported symbol languages.
/// </summary>
public static class SymbolLanguageRules
{
    private static readonly Dictionary<string, string> ExtensionLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        [".cs"] = SymbolLanguageIds.CSharp,
        [".ts"] = SymbolLanguageIds.TypeScript,
        [".tsx"] = SymbolLanguageIds.TypeScript,
        [".js"] = SymbolLanguageIds.JavaScript,
        [".jsx"] = SymbolLanguageIds.JavaScript,
        [".mjs"] = SymbolLanguageIds.JavaScript,
        [".cjs"] = SymbolLanguageIds.JavaScript,
        [".py"] = SymbolLanguageIds.Python,
        [".go"] = SymbolLanguageIds.Go,
        [".rs"] = SymbolLanguageIds.Rust,
        [".java"] = SymbolLanguageIds.Java,
        [".c"] = SymbolLanguageIds.C,
        [".cpp"] = SymbolLanguageIds.Cpp,
        [".cc"] = SymbolLanguageIds.Cpp,
        [".cxx"] = SymbolLanguageIds.Cpp,
        [".hpp"] = SymbolLanguageIds.Cpp,
        [".hh"] = SymbolLanguageIds.Cpp,
        [".hxx"] = SymbolLanguageIds.Cpp,
        [".h"] = SymbolLanguageIds.Cpp,
        [".php"] = SymbolLanguageIds.Php,
        [".rb"] = SymbolLanguageIds.Ruby,
        [".rake"] = SymbolLanguageIds.Ruby,
        [".gemspec"] = SymbolLanguageIds.Ruby,
        [".scala"] = SymbolLanguageIds.Scala,
        [".sc"] = SymbolLanguageIds.Scala,
        [".sh"] = SymbolLanguageIds.Bash,
        [".bash"] = SymbolLanguageIds.Bash,
        [".bats"] = SymbolLanguageIds.Bash,
        [".vue"] = SymbolLanguageIds.Vue,
        [".svelte"] = SymbolLanguageIds.Svelte,
        [".astro"] = SymbolLanguageIds.Astro,
        [".kt"] = SymbolLanguageIds.Kotlin,
        [".kts"] = SymbolLanguageIds.Kotlin,
        [".fs"] = SymbolLanguageIds.FSharp,
        [".fsx"] = SymbolLanguageIds.FSharp,
        [".fsi"] = SymbolLanguageIds.FSharp,
        [".ps1"] = SymbolLanguageIds.PowerShell,
        [".psm1"] = SymbolLanguageIds.PowerShell,
        [".psd1"] = SymbolLanguageIds.PowerShell,
        [".proto"] = SymbolLanguageIds.Protobuf,
        [".graphql"] = SymbolLanguageIds.GraphQL,
        [".gql"] = SymbolLanguageIds.GraphQL,
    };

    private const string Gemfile = "Gemfile";
    private const string Dockerfile = "Dockerfile";
    private const string Containerfile = "Containerfile";

    /// <summary>
    ///     Returns the supported language identifier for a repository-relative path.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns>The language identifier, or <see langword="null" /> when the extension is unsupported.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    public static string? LanguageForPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var separator = path.AsSpan().LastIndexOfAny('/', '\\');
        var fileName = path.AsSpan(separator + 1);
        if (IsDockerfile(fileName))
        {
            return SymbolLanguageIds.Dockerfile;
        }

        var extension = Path.GetExtension(path);
        if (ExtensionLanguages.TryGetValue(extension, out var language))
        {
            return language;
        }

        switch (ManifestPathRules.KnownEcosystem(path))
        {
            case ManifestEcosystems.Make:
                return SymbolLanguageIds.Make;
            case ManifestEcosystems.Just:
                return SymbolLanguageIds.Just;
        }

        if (ManifestPathRules.IsCloudFormationCandidate(path))
        {
            return extension.Equals(ManifestDocumentConstants.JsonExtension, StringComparison.OrdinalIgnoreCase)
                ? SymbolLanguageIds.Json
                : SymbolLanguageIds.Yaml;
        }

        return fileName.Equals(Gemfile, StringComparison.OrdinalIgnoreCase) ? SymbolLanguageIds.Ruby : null;
    }

    /// <summary>Returns whether the file name identifies a Dockerfile or Containerfile.</summary>
    /// <param name="fileName">The path's final segment.</param>
    /// <returns>Whether the name follows a supported container build file pattern.</returns>
    internal static bool IsDockerfile(ReadOnlySpan<char> fileName) =>
        fileName.Equals(Dockerfile, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(Containerfile, StringComparison.OrdinalIgnoreCase)
        || fileName.StartsWith(Dockerfile + ".", StringComparison.OrdinalIgnoreCase)
        || fileName.EndsWith("." + Dockerfile, StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns whether the language uses the manifest symbol reader.</summary>
    public static bool IsManifest(string language) =>
        language is SymbolLanguageIds.Yaml or SymbolLanguageIds.Json or SymbolLanguageIds.Make or SymbolLanguageIds.Just;

    /// <summary>Returns whether the grammar selector identifies a single-file component.</summary>
    /// <param name="language">The language identifier to check.</param>
    /// <returns>Whether the file is a Vue, Svelte, or Astro component.</returns>
    public static bool IsComponent(string language) =>
        language is SymbolLanguageIds.Vue or SymbolLanguageIds.Svelte or SymbolLanguageIds.Astro;

    /// <summary>
    ///     Returns whether a repository-relative path has a supported language.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the extension maps to a supported language.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    public static bool IsSupported(string path) => LanguageForPath(path) is not null;
}
