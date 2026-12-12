using ChangeLens.Core.Analysis.RelatedTests.Constants;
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
        if (language is null or SymbolLanguageIds.Dockerfile or SymbolLanguageIds.Protobuf or SymbolLanguageIds.GraphQL
            || SymbolLanguageRules.IsComponent(language) || SymbolLanguageRules.IsManifest(language))
        {
            return false;
        }

        var segments = RepositoryRelativePath.Segments(path);
        if (segments.Length == 0)
        {
            return false;
        }

        if (language == SymbolLanguageIds.PowerShell)
        {
            return IsPesterTestFile(segments[^1]);
        }

        for (var index = 0; index < segments.Length - 1; index++)
        {
            if (TestDirectoryNames.Contains(segments[index])
                || segments[index].EndsWith(".Tests", StringComparison.OrdinalIgnoreCase)
                || (language == SymbolLanguageIds.Kotlin && index > 0
                    && segments[index - 1].Equals("src", StringComparison.OrdinalIgnoreCase)
                    && segments[index].Equals("androidTest", StringComparison.OrdinalIgnoreCase))
                || (language == SymbolLanguageIds.Ruby && segments[index].Equals("spec", StringComparison.OrdinalIgnoreCase)))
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
            SymbolLanguageIds.Java => EndsWithAny(fileName, "Test.java", "Tests.java", "IT.java")
                || fileName.StartsWith("Test", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.C => EndsWithAny(fileName, "_test.c", "_tests.c")
                || fileName.StartsWith("test_", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.Cpp => EndsWithAny(fileName, "_test.cc", "_test.cpp", "_unittest.cc", "Test.cpp", "_tests.cpp")
                || (fileName.EndsWith(".cpp", StringComparison.OrdinalIgnoreCase)
                    && fileName.StartsWith("test_", StringComparison.OrdinalIgnoreCase)),
            SymbolLanguageIds.Php => fileName.EndsWith("Test.php", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.Ruby => EndsWithAny(fileName, "_spec.rb", "_test.rb")
                || (fileName.EndsWith(".rb", StringComparison.OrdinalIgnoreCase)
                    && fileName.StartsWith("test_", StringComparison.OrdinalIgnoreCase)),
            SymbolLanguageIds.Scala => EndsWithAny(fileName, "Spec.scala", "Suite.scala", "Test.scala", "Tests.scala"),
            SymbolLanguageIds.Bash => fileName.EndsWith(".bats", StringComparison.OrdinalIgnoreCase),
            SymbolLanguageIds.Kotlin => EndsWithAny(fileName, "Test.kt", "Tests.kt", "Spec.kt"),
            SymbolLanguageIds.FSharp => EndsWithAny(fileName, "Tests.fs", "Test.fs"),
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
            SymbolLanguageIds.Java => StripTestAffix(stem, "test", "tests", "test", "it"),
            SymbolLanguageIds.C => StripTestAffix(stem, "test_", "_tests", "_test"),
            SymbolLanguageIds.Cpp => StripTestAffix(stem, "test_", "_unittest", "_tests", "_test", "test"),
            SymbolLanguageIds.Php => StripSuffix(stem, "test"),
            SymbolLanguageIds.Ruby => StripTestAffix(stem, "test_", "_spec", "_test"),
            SymbolLanguageIds.Scala => StripTestAffix(stem, string.Empty, "spec", "suite", "tests", "test"),
            SymbolLanguageIds.Kotlin => StripTestAffix(stem, string.Empty, "tests", "test", "spec"),
            SymbolLanguageIds.FSharp => StripTestAffix(stem, string.Empty, "tests", "test"),
            SymbolLanguageIds.PowerShell => StripSuffix(stem, ".tests"),
            _ => stem,
        };
    }

    /// <summary>Returns whether the name follows Pester's test file naming convention.</summary>
    /// <param name="path">The path or file name to check.</param>
    /// <returns>Whether the path ends in the Pester test suffix.</returns>
    internal static bool IsPesterTestFile(string path) =>
        path.EndsWith(RelatedTestConstants.PesterTestSuffix, StringComparison.OrdinalIgnoreCase);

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

    private static bool EndsWithAny(string value, params string[] suffixes) =>
        suffixes.Any(suffix => value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

    private static string StripTestAffix(string stem, string prefix, params string[] suffixes)
    {
        foreach (var suffix in suffixes)
        {
            if (stem.Length > suffix.Length && stem.EndsWith(suffix, StringComparison.Ordinal))
            {
                return stem[..^suffix.Length];
            }
        }

        return stem.Length > prefix.Length && stem.StartsWith(prefix, StringComparison.Ordinal)
            ? stem[prefix.Length..]
            : stem;
    }
}
