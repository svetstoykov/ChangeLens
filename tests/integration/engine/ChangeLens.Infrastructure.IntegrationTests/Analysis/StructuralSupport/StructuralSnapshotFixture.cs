using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;

/// <summary>
///     Provides real Git snapshot fixtures for structural analysis tests.
/// </summary>
internal static class StructuralSnapshotFixture
{
    /// <summary>
    ///     Writes, stages, and commits several repository-relative files in one commit.
    /// </summary>
    /// <param name="repository">The fixture repository. Cannot be <see langword="null" />.</param>
    /// <param name="message">The commit message. Cannot be <see langword="null" /> or empty.</param>
    /// <param name="files">The paths and exact contents to commit. Cannot be <see langword="null" />.</param>
    /// <returns>The new head revision.</returns>
    internal static string CommitFiles(
        TemporaryGitRepository repository,
        string message,
        IReadOnlyList<(string Path, string Content)> files)
    {
        foreach (var (path, content) in files)
        {
            repository.WriteFile(path, content);
        }

        var output = TemporaryGitRepository.RunGit(["-C", repository.RootPath, "add", "-A"]);
        Assert.Equal(0, output.ExitCode);
        output = TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", message]);
        Assert.Equal(0, output.ExitCode);
        return repository.Revision;
    }

    /// <summary>
    ///     Removes and commits several repository-relative files in one commit.
    /// </summary>
    /// <param name="repository">The fixture repository. Cannot be <see langword="null" />.</param>
    /// <param name="message">The commit message. Cannot be <see langword="null" /> or empty.</param>
    /// <param name="paths">The paths to remove. Cannot be <see langword="null" />.</param>
    /// <returns>The new head revision.</returns>
    internal static string DeleteFiles(
        TemporaryGitRepository repository,
        string message,
        IReadOnlyList<string> paths)
    {
        foreach (var path in paths)
        {
            repository.Remove(path);
        }

        var output = TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", message]);
        Assert.Equal(0, output.ExitCode);
        return repository.Revision;
    }

    /// <summary>
    ///     Creates a snapshot manifest over real blob identities.
    /// </summary>
    /// <param name="repository">The fixture repository. Cannot be <see langword="null" />.</param>
    /// <param name="mergeBase">The captured merge-base revision. Cannot be <see langword="null" />.</param>
    /// <param name="head">The captured head revision. Cannot be <see langword="null" />.</param>
    /// <param name="entries">The captured manifest entries. Cannot be <see langword="null" />.</param>
    /// <returns>The snapshot manifest.</returns>
    internal static SnapshotManifest CreateManifest(
        TemporaryGitRepository repository,
        string mergeBase,
        string head,
        IReadOnlyList<SnapshotManifestEntry> entries)
    {
        var key = Path.GetFullPath(repository.RootPath);
        return new SnapshotManifest(
            Guid.NewGuid(), new string('a', 64), key, "fixture", head, head, mergeBase, entries);
    }

    /// <summary>
    ///     Creates an added-file manifest entry at the head revision.
    /// </summary>
    /// <param name="repository">The fixture repository. Cannot be <see langword="null" />.</param>
    /// <param name="head">The head revision. Cannot be <see langword="null" />.</param>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <returns>The added manifest entry.</returns>
    internal static SnapshotManifestEntry Added(TemporaryGitRepository repository, string head, string path) =>
        SnapshotManifestEntryFixtures.CreateAddedEntry(repository, head, path);

    /// <summary>
    ///     Creates a modified-file manifest entry over both captured revisions.
    /// </summary>
    /// <param name="repository">The fixture repository. Cannot be <see langword="null" />.</param>
    /// <param name="mergeBase">The merge-base revision. Cannot be <see langword="null" />.</param>
    /// <param name="head">The head revision. Cannot be <see langword="null" />.</param>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <returns>The modified manifest entry.</returns>
    internal static SnapshotManifestEntry Modified(
        TemporaryGitRepository repository,
        string mergeBase,
        string head,
        string path) =>
        SnapshotManifestEntryFixtures.CreateEntry(repository, mergeBase, head, path, path, SnapshotChangeCategory.Modified);

    /// <summary>
    ///     Creates a deleted-file manifest entry over the merge-base revision.
    /// </summary>
    /// <param name="repository">The fixture repository. Cannot be <see langword="null" />.</param>
    /// <param name="mergeBase">The merge-base revision. Cannot be <see langword="null" />.</param>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <returns>The deleted manifest entry.</returns>
    internal static SnapshotManifestEntry Deleted(
        TemporaryGitRepository repository,
        string mergeBase,
        string path) =>
        SnapshotManifestEntryFixtures.CreateDeletedEntry(repository, mergeBase, path);
}
