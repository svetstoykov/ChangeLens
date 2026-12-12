using ChangeLens.Core.Analysis.ChangeAnatomy.Helpers;
using ChangeLens.Core.Analysis.Manifests.Helpers;
using ChangeLens.Core.Git.Constants;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Git.Helpers;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>Prioritizes changed files, then files nearest to the changed directories in the frozen tree.</summary>
internal static class CloudFormationCandidateSelector
{
    internal static IReadOnlyList<FrozenGitTreeFile> Select(IReadOnlyList<FrozenGitTreeFile> candidates, IReadOnlyList<SnapshotManifestEntry> entries)
    {
        var changed = entries.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);
        var distances = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var path in changed)
        {
            var directory = Parent(path);
            for (var distance = 0; ; distance++, directory = Parent(directory))
            {
                if (distances.TryGetValue(directory, out var existing) && existing <= distance)
                {
                    break;
                }

                distances[directory] = distance;
                if (directory.Length == 0)
                {
                    break;
                }
            }
        }

        return
        [
            .. candidates.Where(file => changed.Contains(file.Path)).OrderBy(file => file.Path, StringComparer.Ordinal),
            .. candidates.Where(file => !changed.Contains(file.Path) && file.SizeInBytes <= RepositoryProfileConstants.MaximumManifestBytes)
                .OrderBy(file => DistanceToChange(file.Path, distances))
                .ThenBy(file => file.Path, StringComparer.Ordinal)
                .Take(RepositoryProfileConstants.MaximumManifestsPerEcosystem),
        ];
    }

    internal static bool IsUnlistedCandidate(SnapshotManifestEntry entry, IReadOnlySet<string> listedPaths) =>
        entry.HeadEntryMode is GitEntryModeConstants.RegularFile or GitEntryModeConstants.ExecutableFile
        && ManifestPathRules.IsCloudFormationCandidate(entry.Path)
        && ChangeAnatomyPathRules.ExclusionReason(entry.Path) is null
        && !listedPaths.Contains(entry.Path);

    private static int DistanceToChange(string path, Dictionary<string, int> distances)
    {
        var nearest = int.MaxValue;
        var directory = Parent(path);
        for (var distance = 0; ; distance++, directory = Parent(directory))
        {
            if (distances.TryGetValue(directory, out var fromAncestor))
            {
                nearest = Math.Min(nearest, distance + fromAncestor);
            }

            if (directory.Length == 0 || distance >= nearest)
            {
                return nearest;
            }
        }
    }

    private static string Parent(string path)
    {
        var separator = RepositoryRelativePath.LastSeparatorIndex(path);
        return separator < 0 ? string.Empty : path[..separator];
    }
}
