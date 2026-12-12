using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.RepositoryProfile.Helpers;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.RelatedTests.Helpers;

/// <summary>Finds frozen package.json directories selected by declared workspace globs.</summary>
internal static class WorkspaceRootResolver
{
    /// <summary>Resolves package roots relevant to the given linked test files.</summary>
    /// <param name="reader">The reader for the captured Git tree. Cannot be <see langword="null" />.</param>
    /// <param name="treeFiles">The readable files from the captured tree. Cannot be <see langword="null" />.</param>
    /// <param name="linkedFiles">The linked test files and their changed source paths. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">The token to observe while reading manifests.</param>
    /// <param name="onSkip">Receives the path and reason for skipped manifests, or <see langword="null" /> to ignore them.</param>
    /// <returns>A task whose result contains the resolved package root paths.</returns>
    /// <exception cref="OperationCanceledException">The cancellation token is canceled.</exception>
    internal static async Task<Result<IReadOnlySet<string>>> ResolveAsync(
        IFrozenGitTreeReader reader,
        IReadOnlyList<FrozenGitTreeFile> treeFiles,
        IReadOnlyList<RelatedTestFile> linkedFiles,
        CancellationToken cancellationToken,
        Action<string, string>? onSkip = null)
    {
        var ancestorDirectories = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in linkedFiles)
        {
            AddAncestorDirectories(file.Path, ancestorDirectories);
            foreach (var linkedPath in file.LinkedChangedPaths)
            {
                AddAncestorDirectories(linkedPath, ancestorDirectories);
            }
        }

        if (ancestorDirectories.Count == 0)
        {
            return Result.Success<IReadOnlySet<string>>(new HashSet<string>(StringComparer.Ordinal));
        }

        var candidateManifests = treeFiles
            .Where(file => ancestorDirectories.Contains(DirectoryName(file.Path))
                && IsWorkspaceDeclaration(Path.GetFileName(file.Path)))
            .ToArray();
        var declarations = new Dictionary<string, List<(bool Exclusion, string[] Segments)[]>>(StringComparer.Ordinal);
        if (candidateManifests.Length > 0)
        {
            var readResult = await reader.ReadBlobsAsync(candidateManifests, (file, blob) =>
            {
                if (!blob.HasText)
                {
                    onSkip?.Invoke(file.Path, "workspace manifest blob unavailable");
                    return;
                }

                var patternsResult = WorkspaceManifestReader.ReadWorkspacePatterns(
                    file.Path, string.Join('\n', blob.Lines), cancellationToken);
                if (patternsResult.IsFailure)
                {
                    onSkip?.Invoke(file.Path, patternsResult.Errors[0].Code ?? "workspace declaration parse failed");
                    return;
                }

                var patterns = patternsResult.Data!
                    .Where(pattern => !string.IsNullOrWhiteSpace(pattern))
                    .Select(pattern => (pattern.StartsWith('!'), GlobSegments(pattern.StartsWith('!') ? pattern[1..] : pattern)))
                    .ToArray();
                if (patterns.Length > 0)
                {
                    var root = DirectoryName(file.Path);
                    if (!declarations.TryGetValue(root, out var rootDeclarations))
                    {
                        rootDeclarations = [];
                        declarations.Add(root, rootDeclarations);
                    }

                    rootDeclarations.Add(patterns);
                }
            }, cancellationToken);
            if (readResult.IsFailure)
            {
                return Result.ErrorFromResult<IReadOnlySet<string>>(readResult);
            }
        }

        var packageRoots = candidateManifests
            .Where(file => Path.GetFileName(file.Path).Equals(
                WorkspaceManifestConstants.PackageJsonFileName, StringComparison.OrdinalIgnoreCase))
            .Select(file => DirectoryName(file.Path))
            .ToHashSet(StringComparer.Ordinal);
        var roots = new HashSet<string>(StringComparer.Ordinal);
        foreach (var packageRoot in packageRoots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (HasMatchingWorkspaceDeclaration(packageRoot, declarations))
            {
                roots.Add(packageRoot);
            }
        }

        return Result.Success<IReadOnlySet<string>>(roots);
    }

    /// <summary>Returns the closest declared package root containing a repository path.</summary>
    /// <param name="path">The repository-relative file path. Cannot be <see langword="null" />.</param>
    /// <param name="roots">The resolved package root paths. Cannot be <see langword="null" />.</param>
    /// <returns>The closest containing package root, or <see langword="null" /> when none contains the path.</returns>
    internal static string? ClosestRoot(string path, IReadOnlySet<string> roots)
    {
        var directory = DirectoryName(path);
        while (true)
        {
            if (roots.Contains(directory))
            {
                return directory;
            }

            var separator = directory.LastIndexOf('/');
            if (separator < 0)
            {
                return roots.Contains(string.Empty) ? string.Empty : null;
            }

            directory = directory[..separator];
        }
    }

    private static bool IsWorkspaceDeclaration(string fileName) =>
        fileName.Equals(WorkspaceManifestConstants.PackageJsonFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(WorkspaceManifestConstants.PnpmWorkspaceFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(WorkspaceManifestConstants.LernaFileName, StringComparison.OrdinalIgnoreCase);

    private static bool HasMatchingWorkspaceDeclaration(
        string packageRoot,
        IReadOnlyDictionary<string, List<(bool Exclusion, string[] Segments)[]>> declarations)
    {
        var directory = packageRoot;
        while (true)
        {
            if (declarations.TryGetValue(directory, out var rootDeclarations))
            {
                var relativePackage = RelativeTo(packageRoot, directory);
                foreach (var patterns in rootDeclarations)
                {
                    var included = false;
                    foreach (var (exclusion, segments) in patterns)
                    {
                        if (GlobMatches(relativePackage, segments))
                        {
                            included = !exclusion;
                        }
                    }

                    if (included)
                    {
                        return true;
                    }
                }
            }

            if (directory.Length == 0)
            {
                return false;
            }

            var separator = directory.LastIndexOf('/');
            directory = separator < 0 ? string.Empty : directory[..separator];
        }
    }

    private static string[] GlobSegments(string pattern)
    {
        var normalized = pattern.Replace('\\', '/').Trim('/');
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        if (normalized == ".")
        {
            normalized = string.Empty;
        }

        return normalized.Length == 0 ? [] : normalized.Split('/');
    }

    private static bool GlobMatches(string path, IReadOnlyList<string> patternSegments)
    {
        var pathSegments = path.Length == 0 ? Array.Empty<string>() : path.Split('/');
        var matched = new bool[pathSegments.Length + 1];
        var next = new bool[pathSegments.Length + 1];
        matched[0] = true;
        foreach (var patternSegment in patternSegments)
        {
            if (patternSegment == "**")
            {
                next[0] = matched[0];
                for (var index = 1; index < next.Length; index++)
                {
                    next[index] = matched[index] || next[index - 1];
                }
            }
            else
            {
                next[0] = false;
                for (var index = 1; index < next.Length; index++)
                {
                    next[index] = matched[index - 1] && SegmentMatches(pathSegments[index - 1], patternSegment);
                }
            }

            (matched, next) = (next, matched);
        }

        return matched[^1];
    }

    private static bool SegmentMatches(string path, string pattern)
    {
        var pathIndex = 0;
        var patternIndex = 0;
        var lastWildcard = -1;
        var lastWildcardPathIndex = 0;
        while (pathIndex < path.Length)
        {
            if (patternIndex < pattern.Length && (pattern[patternIndex] == '?' || pattern[patternIndex] == path[pathIndex]))
            {
                patternIndex++;
                pathIndex++;
            }
            else if (patternIndex < pattern.Length && pattern[patternIndex] == '*')
            {
                lastWildcard = patternIndex++;
                lastWildcardPathIndex = pathIndex;
            }
            else if (lastWildcard >= 0)
            {
                patternIndex = lastWildcard + 1;
                pathIndex = ++lastWildcardPathIndex;
            }
            else
            {
                return false;
            }
        }

        while (patternIndex < pattern.Length && pattern[patternIndex] == '*')
        {
            patternIndex++;
        }

        return patternIndex == pattern.Length;
    }

    private static void AddAncestorDirectories(string path, ISet<string> directories)
    {
        var directory = DirectoryName(path);
        while (directories.Add(directory))
        {
            var separator = directory.LastIndexOf('/');
            if (separator < 0)
            {
                directories.Add(string.Empty);
                return;
            }

            directory = directory[..separator];
        }
    }

    private static string RelativeTo(string path, string root) => root.Length == 0
        ? path
        : path.Equals(root, StringComparison.Ordinal) ? string.Empty : path[(root.Length + 1)..];

    private static string DirectoryName(string path)
    {
        var separator = path.LastIndexOf('/');
        return separator < 0 ? string.Empty : path[..separator];
    }
}
