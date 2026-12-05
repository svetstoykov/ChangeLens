using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Git.Helpers;

namespace ChangeLens.Core.Analysis.RelatedTests.Helpers;

/// <summary>
///     Provides test path recognition and normalized filename-stem comparison.
/// </summary>
internal static class RelatedTestPathRules
{
    private static readonly HashSet<string> TestDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "tests", "test", "__tests__",
    };

    /// <summary>
    ///     Returns whether a repository-relative path follows a standard test path pattern.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the path is a standard test path.</returns>
    internal static bool IsTestPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var language = SymbolLanguageRules.LanguageForPath(path);
        if (language is null)
        {
            return false;
        }

        var segments = RepositoryRelativePath.Segments(path);
        if (segments.Length == 0)
        {
            return false;
        }

        for (var index = 0; index < segments.Length - 1; index++)
        {
            if (TestDirectoryNames.Contains(segments[index])
                || segments[index].EndsWith(".Tests", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        var fileName = segments[^1];
        return language switch
        {
            SymbolLanguageIds.CSharp => fileName.EndsWith("Tests.cs", StringComparison.OrdinalIgnoreCase)
                || fileName.EndsWith("Test.cs", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.TypeScript or SymbolLanguageIds.JavaScript => fileName.Contains(".test.", StringComparison.OrdinalIgnoreCase)
                || fileName.Contains(".spec.", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.Python => fileName.StartsWith("test_", StringComparison.OrdinalIgnoreCase)
                || fileName.EndsWith("_test.py", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.Go => fileName.EndsWith("_test.go", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.Rust => fileName.EndsWith(".rs", StringComparison.OrdinalIgnoreCase)
                && segments[..^1].Contains("tests", StringComparer.OrdinalIgnoreCase),
            _ => false,
        };
    }

    /// <summary>
    ///     Returns the normalized filename stem used for deterministic filename matching.
    /// </summary>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <param name="language">The recognized language identifier. Cannot be <see langword="null" />.</param>
    /// <param name="stripTestAffixes">Whether test-file affixes are removed from the stem.</param>
    /// <returns>The lower-case normalized stem.</returns>
    internal static string NormalizedStem(string path, string language, bool stripTestAffixes)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(language);
        var fileName = RepositoryManifestFileName(path);
        var stem = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
        if (!stripTestAffixes)
        {
            return stem;
        }

        return language switch
        {
            SymbolLanguageIds.CSharp => StripSuffix(StripSuffix(stem, "tests"), "test"),
            SymbolLanguageIds.TypeScript or SymbolLanguageIds.JavaScript => StripSuffix(StripSuffix(stem, ".test"), ".spec"),
            SymbolLanguageIds.Python => stem.StartsWith("test_", StringComparison.Ordinal) ? stem["test_".Length..] : stem,
            SymbolLanguageIds.Go => StripSuffix(stem, "_test"),
            _ => stem,
        };
    }

    /// <summary>
    ///     Returns the directory distance between a path and the nearest changed directory.
    /// </summary>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <param name="changedDirectories">The changed directory segments. Cannot be <see langword="null" />.</param>
    /// <returns>The smallest segment distance, or <see cref="int.MaxValue" /> when there is no changed directory.</returns>
    internal static int DirectoryDistance(string path, IReadOnlyList<string[]> changedDirectories)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(changedDirectories);
        var segments = RepositoryRelativePath.Segments(path);
        var directory = segments.Length <= 1 ? [] : segments[..^1];
        var minimum = int.MaxValue;
        foreach (var changedDirectory in changedDirectories)
        {
            var common = 0;
            while (common < directory.Length && common < changedDirectory.Length
                && directory[common].Equals(changedDirectory[common], StringComparison.Ordinal))
            {
                common++;
            }

            minimum = Math.Min(minimum, directory.Length + changedDirectory.Length - (2 * common));
        }

        return minimum;
    }

    private static string RepositoryManifestFileName(string path)
    {
        var separator = RepositoryRelativePath.LastSeparatorIndex(path);
        return separator < 0 ? path : path[(separator + 1)..];
    }

    private static string StripSuffix(string value, string suffix) =>
        value.EndsWith(suffix, StringComparison.Ordinal) && value.Length > suffix.Length ? value[..^suffix.Length] : value;
}
