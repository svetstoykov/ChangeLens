using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.Comparisons.Services;
using ChangeLens.Infrastructure.Repositories.Services;
using ChangeLens.Infrastructure.Git.Services;
using ChangeLens.Infrastructure.IntegrationTests.Git.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Comparisons;

/// <summary>
///     Verifies real Git comparison freshness semantics and read-only behavior.
/// </summary>
public sealed class GitComparisonFreshnessCheckerIntegrationTests
{
    /// <summary>
    ///     Returns current for unchanged repository facts without mutating the repository.
    /// </summary>
    [Fact]
    public async Task CheckAsyncUnchangedRepositoryReturnsCurrentWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Current, result.Data!.State);
    }

    /// <summary>
    ///     Returns stale for external edits, staging changes, and untracked additions.
    /// </summary>
    /// <param name="change">The repository change applied after preparation.</param>
    [Theory]
    [InlineData("edit")]
    [InlineData("stage")]
    [InlineData("untracked")]
    public async Task CheckAsyncWorkingTreeChangesReturnStaleWithoutMutation(string change)
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);
        switch (change)
        {
            case "edit":
                repository.WriteFile("fixture.txt", "external edit\n");
                break;
            case "stage":
                repository.WriteFile("fixture.txt", "staged edit\n");
                repository.Stage("fixture.txt");
                break;
            case "untracked":
                repository.WriteFile("untracked.txt", "untracked\n");
                break;
        }

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Stale, result.Data!.State);
    }

    /// <summary>
    ///     Returns stale when the checked-out branch changes at the same revision.
    /// </summary>
    [Fact]
    public async Task CheckAsyncBranchSwitchReturnsStaleWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);
        repository.CheckoutBranch("topic");

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Stale, result.Data!.State);
    }

    /// <summary>
    ///     Returns stale when the selected target moves or is deleted.
    /// </summary>
    /// <param name="deleteTarget">Whether to delete the target instead of moving it.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CheckAsyncTargetChangeReturnsStaleWithoutMutation(bool deleteTarget)
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);
        if (deleteTarget)
        {
            var deletion = TemporaryGitRepository.RunGit(
                ["-C", repository.RootPath, "update-ref", "-d", "refs/heads/topic"]);
            Assert.Equal(0, deletion.ExitCode);
        }
        else
        {
            repository.CheckoutBranch("topic");
            repository.CommitFile("target.txt", "target\n", "move target");
            repository.CheckoutBranch("main");
        }

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Stale, result.Data!.State);
    }

    /// <summary>
    ///     Keeps a changed file current when its normalized status facts remain the same.
    /// </summary>
    [Fact]
    public async Task CheckAsyncSameStatusContentEditReturnsCurrentWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.WriteFile("fixture.txt", "first edit\n");
        var prepared = await PrepareAsync(repository);
        repository.WriteFile("fixture.txt", "second edit\n");

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Current, result.Data!.State);
    }

    /// <summary>
    ///     Returns stale when a staged prepared change is unstaged without mutating the repository further.
    /// </summary>
    [Fact]
    public async Task CheckAsyncUnstageReturnsStaleWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.WriteFile("fixture.txt", "staged edit\n");
        repository.Stage("fixture.txt");
        var prepared = await PrepareAsync(repository);
        var unstage = TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "restore", "--staged", "fixture.txt"]);
        Assert.Equal(0, unstage.ExitCode);

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Stale, result.Data!.State);
    }

    /// <summary>
    ///     Keeps a prepared source comparison current when only the unrelated working tree changes.
    /// </summary>
    /// <param name="change">The working-tree change applied after preparation.</param>
    [Theory]
    [InlineData("edit")]
    [InlineData("stage")]
    [InlineData("untracked")]
    public async Task CheckAsyncSourceWorkingTreeChangesRemainCurrentWithoutMutation(string change)
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CreateLocalBranch("feature");
        var prepared = await PrepareAsync(repository, "refs/heads/feature");
        switch (change)
        {
            case "edit":
                repository.WriteFile("fixture.txt", "external edit\n");
                break;
            case "stage":
                repository.WriteFile("fixture.txt", "staged edit\n");
                repository.Stage("fixture.txt");
                break;
            case "untracked":
                repository.WriteFile("untracked.txt", "untracked\n");
                break;
        }

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Current, result.Data!.State);
        Assert.Equal(prepared.Source!.Revision, result.Data.SourceRevision);
    }

    /// <summary>
    ///     Returns stale when the source ref gains a commit.
    /// </summary>
    [Fact]
    public async Task CheckAsyncSourceNewCommitReturnsStaleWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CreateLocalBranch("feature");
        var prepared = await PrepareAsync(repository, "refs/heads/feature");
        repository.CheckoutBranch("feature");
        repository.CommitFile("feature.txt", "feature\n", "feature work");
        repository.CheckoutBranch("main");

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Stale, result.Data!.State);
    }

    /// <summary>
    ///     Returns stale when the source ref is deleted.
    /// </summary>
    [Fact]
    public async Task CheckAsyncSourceDeletionReturnsStaleWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CreateLocalBranch("feature");
        var prepared = await PrepareAsync(repository, "refs/heads/feature");
        var deletion = TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "update-ref", "-d", "refs/heads/feature"]);
        Assert.Equal(0, deletion.ExitCode);

        var result = await CheckWithoutMutationAsync(repository, prepared);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Stale, result.Data!.State);
    }

    /// <summary>
    ///     Returns stale for an unresolvable source, matching the unresolvable-target behavior.
    /// </summary>
    [Fact]
    public async Task CheckAsyncUnresolvableSourceReturnsStaleWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);
        var checker = CreateChecker(new GitCliCommandRunner());

        var result = await checker.CheckAsync(
            repository.RootPath,
            prepared.Target.FullName,
            "refs/heads/missing-source",
            prepared.FreshnessToken,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(ComparisonFreshnessState.Stale, result.Data!.State);
    }

    /// <summary>
    ///     Rejects a malformed source reference with the stable target-invalid error.
    /// </summary>
    [Fact]
    public async Task CheckAsyncMalformedSourceReturnsTargetInvalidWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var checker = CreateChecker(new GitCliCommandRunner());

        var result = await checker.CheckAsync(
            repository.RootPath,
            "refs/heads/topic",
            "topic",
            new string('0', 64),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("comparison.targetInvalid", Assert.Single(result.Errors).Code);
    }

    /// <summary>
    ///     Returns the current token equal to the prepared token while leaving the repository unchanged.
    /// </summary>
    [Fact]
    public async Task GetCurrentTokenAsyncUnchangedRepositoryReturnsThePreparedTokenWithoutMutation()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);
        var checker = CreateChecker(new GitCliCommandRunner());
        var before = RepositoryStateSnapshot.Capture(repository.RootPath);

        var result = await checker.GetCurrentTokenAsync(
            repository.RootPath,
            prepared.Target.FullName,
            null,
            TestContext.Current.CancellationToken);

        var after = RepositoryStateSnapshot.Capture(repository.RootPath);
        Assert.True(result.IsSuccess);
        Assert.Equal(prepared.FreshnessToken, result.Data);
        Assert.Equal(before.PorcelainStatus, after.PorcelainStatus);
        Assert.Equal(before.FileHashes, after.FileHashes);
    }

    /// <summary>
    ///     Returns a different current token after a working-tree edit, matching the stale freshness semantics.
    /// </summary>
    [Fact]
    public async Task GetCurrentTokenAsyncWorkingTreeEditReturnsADifferentToken()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);
        repository.WriteFile("fixture.txt", "external edit\n");
        var checker = CreateChecker(new GitCliCommandRunner());

        var result = await checker.GetCurrentTokenAsync(
            repository.RootPath,
            prepared.Target.FullName,
            null,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(prepared.FreshnessToken, result.Data);
    }

    /// <summary>
    ///     Returns the target-unavailable failure when the target reference no longer exists.
    /// </summary>
    [Fact]
    public async Task GetCurrentTokenAsyncDeletedTargetReturnsTargetUnavailable()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var prepared = await PrepareAsync(repository);
        var deletion = TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "update-ref", "-d", "refs/heads/topic"]);
        Assert.Equal(0, deletion.ExitCode);
        var checker = CreateChecker(new GitCliCommandRunner());

        var result = await checker.GetCurrentTokenAsync(
            repository.RootPath,
            prepared.Target.FullName,
            null,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("comparison.targetUnavailable", Assert.Single(result.Errors).Code);
    }

    /// <summary>
    ///     Returns the target-unavailable failure when the source reference no longer exists.
    /// </summary>
    [Fact]
    public async Task GetCurrentTokenAsyncDeletedSourceReturnsTargetUnavailable()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CreateLocalBranch("feature");
        var prepared = await PrepareAsync(repository, "refs/heads/feature");
        var deletion = TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "update-ref", "-d", "refs/heads/feature"]);
        Assert.Equal(0, deletion.ExitCode);
        var checker = CreateChecker(new GitCliCommandRunner());

        var result = await checker.GetCurrentTokenAsync(
            repository.RootPath,
            prepared.Target.FullName,
            prepared.Source!.FullName,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("comparison.targetUnavailable", Assert.Single(result.Errors).Code);
    }

    /// <summary>
    ///     Rejects a malformed target reference with the stable target-invalid error.
    /// </summary>
    [Fact]
    public async Task GetCurrentTokenAsyncMalformedTargetReturnsTargetInvalid()
    {
        using var repository = new TemporaryGitRepository();
        var checker = CreateChecker(new GitCliCommandRunner());

        var result = await checker.GetCurrentTokenAsync(
            repository.RootPath,
            "topic",
            null,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("comparison.targetInvalid", Assert.Single(result.Errors).Code);
    }

    private static async Task<PreparedComparison> PrepareAsync(
        TemporaryGitRepository repository,
        string? source = null)
    {
        var preparer = CreatePreparer(new GitCliCommandRunner());
        var result = await preparer.PrepareAsync(
            repository.RootPath,
            "refs/heads/topic",
            source,
            TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        return result.Data!;
    }

    private static async Task<ChangeLens.Core.Results.Models.Result<ComparisonFreshnessCheck>>
        CheckWithoutMutationAsync(
            TemporaryGitRepository repository,
            PreparedComparison prepared)
    {
        var before = RepositoryStateSnapshot.Capture(repository.RootPath);
        var runner = new GitCliCommandRunner();
        var checker = CreateChecker(runner);

        var result = await checker.CheckAsync(
            repository.RootPath,
            prepared.Target.FullName,
            prepared.Source?.FullName,
            prepared.FreshnessToken,
            TestContext.Current.CancellationToken);

        var after = RepositoryStateSnapshot.Capture(repository.RootPath);
        Assert.Equal(before.PorcelainStatus, after.PorcelainStatus);
        Assert.Equal(before.FileHashes, after.FileHashes);
        return result;
    }

    private static GitComparisonPreparer CreatePreparer(
        ChangeLens.Core.Git.Interfaces.IGitCommandRunner runner)
    {
        var inspector = new ChangeLens.Core.Git.Services.GitRepositoryInspector(
            runner,
            new PhysicalRepositoryPathResolver(),
            NullLogger<ChangeLens.Core.Git.Services.GitRepositoryInspector>.Instance);
        return new GitComparisonPreparer(
            inspector,
            new GitComparisonTargetDiscovery(inspector, runner, NullLogger<GitComparisonTargetDiscovery>.Instance),
            runner,
            new ComparisonFileSummaryComposer(),
            NullLogger<GitComparisonPreparer>.Instance);
    }

    private static GitComparisonFreshnessChecker CreateChecker(
        ChangeLens.Core.Git.Interfaces.IGitCommandRunner runner)
    {
        var inspector = new ChangeLens.Core.Git.Services.GitRepositoryInspector(
            runner,
            new PhysicalRepositoryPathResolver(),
            NullLogger<ChangeLens.Core.Git.Services.GitRepositoryInspector>.Instance);
        return new GitComparisonFreshnessChecker(
            inspector,
            new GitComparisonTargetDiscovery(inspector, runner, NullLogger<GitComparisonTargetDiscovery>.Instance),
            runner,
            NullLogger<GitComparisonFreshnessChecker>.Instance);
    }
}
