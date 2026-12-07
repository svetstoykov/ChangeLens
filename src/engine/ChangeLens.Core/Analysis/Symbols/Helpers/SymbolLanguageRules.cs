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
    };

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
        return extension.Length > 0 && ExtensionLanguages.TryGetValue(extension, out var language) ? language : null;
    }

    /// <summary>
    ///     Returns whether a repository-relative path has a supported language.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the extension maps to a supported language.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    public static bool IsSupported(string path) => LanguageForPath(path) is not null;
}
