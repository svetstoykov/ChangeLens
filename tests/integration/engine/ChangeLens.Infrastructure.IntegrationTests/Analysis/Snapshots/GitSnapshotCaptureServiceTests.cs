using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Snapshots.Services;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.Comparisons.Interfaces;
using ChangeLens.Core.Comparisons.Services;
using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Core.Git.Models;
using ChangeLens.Infrastructure.Git.Services;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots.Support;
using ChangeLens.Infrastructure.IntegrationTests.Git.Support;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots;

/// <summary>
///     Verifies real-Git committed snapshot capture semantics and manifest-hash behavior.
/// </summary>
public sealed class GitSnapshotCaptureServiceTests
{
    /// <summary>
    ///     Asynchronously captures renames, deletions, additions, and type changes with their exact Git facts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncRecordsEveryCommittedCategoryWithGitFacts()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("kept.txt", "kept\n", "add kept");
        repository.CommitFile("removed.txt", "removed\n", "add removed");
        repository.CommitFile("link-source.txt", "link\n", "add link source");
        repository.CreateLocalBranch("topic");
        repository.Move("kept.txt", "renamed.txt");
        repository.Remove("removed.txt");
        repository.ReplaceWithSymbolicLink("link-source.txt", "renamed.txt");
        repository.CommitFile("added.txt", "added\n", "rename, delete, retype, and add");

        var result = await CaptureAsync(repository, "refs/heads/topic");

        Assert.True(result.IsSuccess);
        var entries = result.Data!.Manifest.Entries.ToDictionary(entry => entry.Path, StringComparer.Ordinal);
        Assert.Equal(SnapshotChangeCategory.Renamed, entries["renamed.txt"].Category);
        Assert.Equal("kept.txt", entries["renamed.txt"].OriginalPath);
        Assert.Equal(SnapshotChangeCategory.Deleted, entries["removed.txt"].Category);
        Assert.Equal("000000", entries["removed.txt"].HeadEntryMode);
        Assert.Equal(new string('0', entries["removed.txt"].MergeBaseObjectId.Length), entries["removed.txt"].HeadObjectId);
        Assert.Equal(SnapshotChangeCategory.Added, entries["added.txt"].Category);
        Assert.Equal("000000", entries["added.txt"].MergeBaseEntryMode);
        Assert.Equal(SnapshotChangeCategory.TypeChanged, entries["link-source.txt"].Category);
        Assert.Equal("120000", entries["link-source.txt"].HeadEntryMode);
        Assert.Equal(0, result.Data.ExcludedUncommittedCounts.Total);
    }

    /// <summary>
    ///     Asynchronously counts one staged-and-unstaged lineage once while keeping it out of the manifest.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncCountsOverlappingUncommittedLineageOnceAndExcludesIt()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CommitFile("committed.txt", "committed\n", "committed work");
        repository.WriteFile("live.txt", "staged\n");
        repository.Stage("live.txt");
        repository.WriteFile("live.txt", "staged then edited\n");
        repository.WriteFile("fresh.txt", "untracked\n");

        var result = await CaptureAsync(repository, "refs/heads/topic");

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Data!.ExcludedUncommittedCounts.Total);
        Assert.Equal(1, result.Data.ExcludedUncommittedCounts.Staged);
        Assert.Equal(1, result.Data.ExcludedUncommittedCounts.Unstaged);
        Assert.Equal(1, result.Data.ExcludedUncommittedCounts.Untracked);
        Assert.DoesNotContain(result.Data.Manifest.Entries, entry => entry.Path is "live.txt" or "fresh.txt");
    }

    /// <summary>
    ///     Asynchronously proves the manifest hash covers committed content and ignores excluded counts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncManifestHashIsStableAcrossCapturesAndIgnoresExcludedCounts()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CommitFile("committed.txt", "committed\n", "committed work");

        var first = await CaptureAsync(repository, "refs/heads/topic");
        repository.WriteFile("live.txt", "untracked\n");
        var second = await CaptureAsync(repository, "refs/heads/topic");

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(first.Data!.Manifest.ManifestHash, second.Data!.Manifest.ManifestHash);
        Assert.NotEqual(first.Data.Manifest.SnapshotId, second.Data.Manifest.SnapshotId);
        Assert.Equal(64, first.Data.Manifest.ManifestHash.Length);
        Assert.DoesNotContain(first.Data.Manifest.ManifestHash, character => !char.IsAsciiDigit(character) &&
            !char.IsAsciiLetterLower(character));
        Assert.Equal(0, first.Data.ExcludedUncommittedCounts.Total);
        Assert.Equal(1, second.Data.ExcludedUncommittedCounts.Total);
    }

    /// <summary>
    ///     Asynchronously proves an added committed file changes the manifest hash.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncManifestHashChangesWithCommittedContent()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CommitFile("first.txt", "first\n", "first commit");

        var before = await CaptureAsync(repository, "refs/heads/topic");
        repository.CommitFile("second.txt", "second\n", "second commit");
        var after = await CaptureAsync(repository, "refs/heads/topic");

        Assert.True(before.IsSuccess);
        Assert.True(after.IsSuccess);
        Assert.NotEqual(before.Data!.Manifest.ManifestHash, after.Data!.Manifest.ManifestHash);
    }

    /// <summary>
    ///     Asynchronously fails the run as stale when the accepted HEAD revision no longer matches.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncStaleHeadRevisionFailsWithStaleAtCapture()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CommitFile("committed.txt", "committed\n", "committed work");
        var acceptedHead = repository.Revision;
        repository.CommitFile("moved.txt", "moved\n", "head moves after acceptance");

        var result = await CaptureAsync(repository, "refs/heads/topic", acceptedHead);

        Assert.True(result.IsFailure);
        Assert.Equal(AnalysisFailureCode.StaleAtCapture, result.Errors[0].Code);
    }

    /// <summary>
    ///     Asynchronously captures a SHA-256 repository with full-length object identifiers.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncSupportsSha256ObjectIdentifiers()
    {
        Assert.SkipUnless(TemporaryGitRepository.SupportsObjectFormat("sha256"),
            "The installed Git does not support the sha256 object format.");
        using var repository = new TemporaryGitRepository(objectFormat: "sha256");
        repository.CreateLocalBranch("topic");
        repository.CommitFile("committed.txt", "committed\n", "committed work");

        var result = await CaptureAsync(repository, "refs/heads/topic");

        Assert.True(result.IsSuccess);
        Assert.All(result.Data!.Manifest.Entries, entry => Assert.Equal(64, entry.HeadObjectId.Length));
    }

    /// <summary>
    ///     Asynchronously verifies each unparseable Git output path logs a warning naming what could not be read.
    /// </summary>
    /// <param name="command">The Git command whose output is replaced.</param>
    /// <param name="expectedWarning">The warning text expected for that command.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("target", "could not resolve a single target revision")]
    [InlineData("HEAD", "could not resolve a single HEAD revision")]
    [InlineData("diff", "could not parse committed diff output")]
    [InlineData("status", "could not parse working-tree status output")]
    public async Task CaptureAsyncLogsAWarningWhenGitOutputCannotBeParsed(string command, string expectedWarning)
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CommitFile("committed.txt", "committed\n", "committed work");
        var runner = new OutputRewritingGitCommandRunner(
            new GitCliCommandRunner(), gitCommand => Selects(gitCommand, command), "unparseable output\n");
        var logger = new RecordingLogger<GitSnapshotCaptureService>();

        var result = await CaptureAsync(repository, "refs/heads/topic", runner: runner, logger: logger);

        Assert.Equal(SnapshotErrorCode.CaptureFailed, Assert.Single(result.Errors).Code);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning
            && entry.Message.Contains(expectedWarning, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Asynchronously verifies a file-summary composition failure logs a warning with its error code.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncLogsAWarningWhenExcludedCountsCannotBeComposed()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CommitFile("committed.txt", "committed\n", "committed work");
        var logger = new RecordingLogger<GitSnapshotCaptureService>();

        var result = await CaptureAsync(
            repository, "refs/heads/topic", composer: new FailingComparisonFileSummaryComposer(), logger: logger);

        Assert.Equal(SnapshotErrorCode.CaptureFailed, Assert.Single(result.Errors).Code);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning
            && entry.Message.Contains("could not compose excluded working-tree counts", StringComparison.Ordinal)
            && entry.Message.Contains(FailingComparisonFileSummaryComposer.ErrorCode, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Asynchronously captures a non-checked-out source commit while ignoring the unrelated working tree.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncSourceUsesSourceCommitAndSkipsWorkingTreeFacts()
    {
        using var repository = new TemporaryGitRepository();
        var baseRevision = repository.Revision;
        repository.CreateLocalBranch("topic");
        repository.CreateLocalBranch("feature");
        repository.CheckoutBranch("feature");
        repository.CommitFile("feature.txt", "feature\n", "feature work");
        var featureRevision = repository.Revision;
        repository.CheckoutBranch("main");
        repository.WriteFile("fixture.txt", "dirty working tree\n");
        repository.WriteFile("untracked.txt", "untracked\n");

        var result = await CaptureAsync(
            repository,
            "refs/heads/topic",
            acceptedHeadRevision: featureRevision,
            sourceReference: "refs/heads/feature");

        Assert.True(result.IsSuccess);
        Assert.Equal(featureRevision, result.Data!.Manifest.HeadRevision);
        Assert.Equal(baseRevision, result.Data.Manifest.MergeBaseRevision);
        Assert.Equal("refs/heads/feature", result.Data.Manifest.SourceReference);
        Assert.Contains(result.Data.Manifest.Entries, entry => entry.Path == "feature.txt");
        Assert.Equal(0, result.Data.ExcludedUncommittedCounts.Total);
        Assert.Equal(0, result.Data.ExcludedUncommittedCounts.Staged);
        Assert.Equal(0, result.Data.ExcludedUncommittedCounts.Unstaged);
        Assert.Equal(0, result.Data.ExcludedUncommittedCounts.Untracked);
    }

    /// <summary>
    ///     Asynchronously fails the run as stale when the accepted source revision no longer matches.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncStaleSourceRevisionFailsWithStaleAtCapture()
    {
        using var repository = new TemporaryGitRepository();
        var baseRevision = repository.Revision;
        repository.CreateLocalBranch("topic");
        repository.CreateLocalBranch("feature");
        repository.CheckoutBranch("feature");
        repository.CommitFile("feature.txt", "feature\n", "feature work");
        repository.CheckoutBranch("main");

        var result = await CaptureAsync(
            repository,
            "refs/heads/topic",
            acceptedHeadRevision: baseRevision,
            sourceReference: "refs/heads/feature");

        Assert.True(result.IsFailure);
        Assert.Equal(AnalysisFailureCode.StaleAtCapture, result.Errors[0].Code);
    }

    /// <summary>
    ///     Asynchronously proves the analyzed source reference is part of the manifest hash.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CaptureAsyncSourceReferenceChangesTheManifestHash()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        repository.CreateLocalBranch("feature");

        var headCapture = await CaptureAsync(repository, "refs/heads/topic");
        var sourceCapture = await CaptureAsync(
            repository,
            "refs/heads/topic",
            sourceReference: "refs/heads/feature");

        Assert.True(headCapture.IsSuccess);
        Assert.True(sourceCapture.IsSuccess);
        Assert.Equal(headCapture.Data!.Manifest.Entries, sourceCapture.Data!.Manifest.Entries);
        Assert.NotEqual(headCapture.Data.Manifest.ManifestHash, sourceCapture.Data.Manifest.ManifestHash);
    }

    private static bool Selects(GitCommand gitCommand, string command) => command switch
    {
        "target" => gitCommand.Arguments.Contains("rev-parse")
            && !gitCommand.Arguments.Contains("HEAD^{commit}"),
        "HEAD" => gitCommand.Arguments.Contains("HEAD^{commit}"),
        "diff" => gitCommand.Arguments.Contains("--raw"),
        "status" => gitCommand.Arguments.Contains("status"),
        _ => throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown fixture command."),
    };

    private static async Task<ChangeLens.Core.Results.Models.Result<SnapshotCapture>> CaptureAsync(
        TemporaryGitRepository repository,
        string target,
        string? acceptedHeadRevision = null,
        IGitCommandRunner? runner = null,
        IComparisonFileSummaryComposer? composer = null,
        ILogger<GitSnapshotCaptureService>? logger = null,
        string? sourceReference = null)
    {
        var before = RepositoryStateSnapshot.Capture(repository.RootPath);
        var service = new GitSnapshotCaptureService(
            runner ?? new GitCliCommandRunner(),
            composer ?? new ComparisonFileSummaryComposer(),
            logger ?? NullLogger<GitSnapshotCaptureService>.Instance);
        var targetRevision = TemporaryGitRepository
            .RunGit(["-C", repository.RootPath, "rev-parse", "--verify", target + "^{commit}"]).StandardOutput.Trim();
        var analyzedRevision = acceptedHeadRevision ??
            (sourceReference is null
                ? repository.Revision
                : TemporaryGitRepository.RunGit(
                    ["-C", repository.RootPath, "rev-parse", "--verify", sourceReference + "^{commit}"]).StandardOutput.Trim());
        var request = new SnapshotCaptureRequest(
            Guid.NewGuid(),
            repository.RootPath,
            repository.RootPath,
            target,
            targetRevision,
            analyzedRevision,
            sourceReference);

        var result = await service.CaptureAsync(request, TestContext.Current.CancellationToken);

        var after = RepositoryStateSnapshot.Capture(repository.RootPath);
        Assert.Equal(before.PorcelainStatus, after.PorcelainStatus);
        Assert.Equal(before.FileHashes, after.FileHashes);
        return result;
    }
}
