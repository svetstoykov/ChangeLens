using ChangeLens.Core.Analysis.RelatedTests.Helpers;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Git.Helpers;

namespace ChangeLens.Core.AnalysisRuns.Helpers;

/// <summary>
///     Provides path-based classification of changed files as code, test, or benchmark.
/// </summary>
internal static class ChangedFilePathRules
{
    private const string BenchmarkDirectorySuffix = ".Benchmark";
    private const string BenchmarksDirectorySuffix = ".Benchmarks";
    private const string BenchmarkStemSuffix = "Benchmark";
    private const string BenchmarksStemSuffix = "Benchmarks";
    private const string BenchStemSuffix = "_bench";

    private static readonly HashSet<string> BenchmarkDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "bench", "benchmark", "benchmarks",
    };

    /// <summary>
    ///     Classifies a repository-relative path as <see cref="ChangedFileKind.Test" />,
    ///     <see cref="ChangedFileKind.Benchmark" />, or <see cref="ChangedFileKind.Code" />.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Test classification takes precedence over benchmark classification when a path matches both rules.
    ///     </para>
    /// </remarks>
    /// <param name="path">The repository-relative path to classify. Cannot be <see langword="null" />.</param>
    /// <returns>The classified file kind.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    internal static ChangedFileKind Classify(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (RelatedTestPathRules.IsTestPath(path))
        {
            return ChangedFileKind.Test;
        }

        return IsBenchmarkPath(path) ? ChangedFileKind.Benchmark : ChangedFileKind.Code;
    }

    /// <summary>
    ///     Returns whether a repository-relative path follows a standard benchmark path pattern.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the path is a standard benchmark path; otherwise, <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    internal static bool IsBenchmarkPath(string path)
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

        for (var index = 0; index < segments.Length - 1; index++)
        {
            var segment = segments[index];
            if (BenchmarkDirectoryNames.Contains(segment)
                || segment.EndsWith(BenchmarkDirectorySuffix, StringComparison.OrdinalIgnoreCase)
                || segment.EndsWith(BenchmarksDirectorySuffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        var stem = Path.GetFileNameWithoutExtension(segments[^1]);
        return stem.EndsWith(BenchmarkStemSuffix, StringComparison.OrdinalIgnoreCase)
            || stem.EndsWith(BenchmarksStemSuffix, StringComparison.OrdinalIgnoreCase)
            || stem.EndsWith(BenchStemSuffix, StringComparison.OrdinalIgnoreCase);
    }
}
