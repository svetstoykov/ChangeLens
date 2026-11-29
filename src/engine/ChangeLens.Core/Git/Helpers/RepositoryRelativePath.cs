namespace ChangeLens.Core.Git.Helpers;

/// <summary>
///     Applies one separator rule to repository-relative paths: both <c>/</c> and <c>\</c> separate segments.
/// </summary>
internal static class RepositoryRelativePath
{
    /// <summary>
    ///     Finds the last segment separator in a repository-relative path.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect.</param>
    /// <returns>The zero-based index of the last separator, or -1 when the path has none.</returns>
    internal static int LastSeparatorIndex(ReadOnlySpan<char> path) => path.LastIndexOfAny('/', '\\');

    /// <summary>
    ///     Finds the first segment separator in a repository-relative path.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect.</param>
    /// <returns>The zero-based index of the first separator, or -1 when the path has none.</returns>
    internal static int FirstSeparatorIndex(ReadOnlySpan<char> path) => path.IndexOfAny('/', '\\');

    /// <summary>
    ///     Splits a repository-relative path into its non-empty segments.
    /// </summary>
    /// <param name="path">The repository-relative path to split. Cannot be <see langword="null" />.</param>
    /// <returns>The non-empty path segments.</returns>
    internal static string[] Segments(string path) =>
        path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
}
