using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Snapshots.Services;
using ChangeLens.Core.Comparisons.Services;
using ChangeLens.Infrastructure.Git.Services;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots.Support;
using ChangeLens.Infrastructure.IntegrationTests.Git.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots;

/// <summary>
///     Verifies the finish-time excluded uncommitted recount against a real Git repository.
/// </summary>
public sealed class GitExcludedUncommittedCounterTests
{
    /// <summary>
    ///     Verifies that the recount reads the working tree without mutation, counts each uncommitted lineage once,
    ///     and treats the committed manifest entries as committed files.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CountAsyncReadsWorkingTreeWithoutMutationAndCountsEachLineageOnce()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("committed.txt", "committed\n", "add committed file");
        var entries = new[]
        {
            new SnapshotManifestEntry(
                "committed.txt", null, SnapshotChangeCategory.Modified, "100644", "100644",
                new string('a', 40), new string('b', 40)),
        };
        var counter = CreateCounter();

        var clean = await counter.CountAsync(repository.RootPath, entries, TestContext.Current.CancellationToken);
        repository.WriteFile("committed.txt", "working tree edit\n");
        repository.WriteFile("fresh.txt", "untracked\n");
        var before = RepositoryStateSnapshot.Capture(repository.RootPath);
        var dirty = await counter.CountAsync(repository.RootPath, entries, TestContext.Current.CancellationToken);
        var after = RepositoryStateSnapshot.Capture(repository.RootPath);

        Assert.True(clean.IsSuccess);
        Assert.Equal(0, clean.Data!.Total);
        Assert.True(dirty.IsSuccess);
        Assert.Equal(2, dirty.Data!.Total);
        Assert.Equal(0, dirty.Data.Staged);
        Assert.Equal(1, dirty.Data.Unstaged);
        Assert.Equal(1, dirty.Data.Untracked);
        Assert.Equal(0, dirty.Data.Conflicted);
        Assert.Equal(before.PorcelainStatus, after.PorcelainStatus);
        Assert.Equal(before.FileHashes, after.FileHashes);
    }

    /// <summary>
    ///     Verifies that unreadable working-tree status output fails with the stable capture-failed code.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CountAsyncFailsWhenStatusOutputCannotBeParsed()
    {
        using var repository = new TemporaryGitRepository();
        var counter = CreateCounter(new OutputRewritingGitCommandRunner(
            new GitCliCommandRunner(),
            command => command.Arguments.Contains("status"),
            "unparseable status output\n"));

        var result = await counter.CountAsync(repository.RootPath, [], TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(SnapshotErrorCode.CaptureFailed, Assert.Single(result.Errors).Code);
    }

    private static GitExcludedUncommittedCounter CreateCounter(
        ChangeLens.Core.Git.Interfaces.IGitCommandRunner? runner = null) =>
        new(
            runner ?? new GitCliCommandRunner(),
            new ComparisonFileSummaryComposer(),
            NullLogger<GitExcludedUncommittedCounter>.Instance);
}
