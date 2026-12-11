using ChangeLens.Core.Analysis.Symbols.Constants;

namespace ChangeLens.Core.Analysis.Symbols.Helpers;

/// <summary>
///     Provides the file-extension table that maps repository paths to supported languages.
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
    };

    private const string Gemfile = "Gemfile";

    /// <summary>
    ///     Returns the supported language identifier for a repository-relative path.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns>The language identifier, or <see langword="null" /> when the extension is unsupported.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    public static string? LanguageForPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var extension = Path.GetExtension(path);
        if (ExtensionLanguages.TryGetValue(extension, out var language))
        {
            return language;
        }

        var separator = path.AsSpan().LastIndexOfAny('/', '\\');
        return path.AsSpan(separator + 1).Equals(Gemfile, StringComparison.OrdinalIgnoreCase)
            ? SymbolLanguageIds.Ruby
            : null;
    }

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
