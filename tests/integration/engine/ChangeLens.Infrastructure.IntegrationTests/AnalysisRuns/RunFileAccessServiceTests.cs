using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.AnalysisRuns.Services;
using ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies run file access against a real Git repository, a real snapshot capture, and a real run store.
/// </summary>
public sealed class RunFileAccessServiceTests(RunFileAccessFixture fixture) : IClassFixture<RunFileAccessFixture>
{
    /// <summary>Asynchronously lists every manifest row with its category, previous path, and withheld flag.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ListChangedFilesAsyncReturnsEveryManifestRowWithCategoryAndWithheldFlag()
    {
        var result = await fixture.CreateService().ListChangedFilesAsync(fixture.CompletedRunId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var files = result.Data!.ToDictionary(file => file.Path, StringComparer.Ordinal);
        Assert.Equal(SnapshotChangeCategory.Added, files["added.txt"].Category);
        Assert.Equal(SnapshotChangeCategory.Modified, files["modified.txt"].Category);
        Assert.Equal(SnapshotChangeCategory.Deleted, files["removed.txt"].Category);
        Assert.Equal(SnapshotChangeCategory.Renamed, files["renamed.txt"].Category);
        Assert.Equal("kept.txt", files["renamed.txt"].PreviousPath);
        Assert.Equal(SnapshotChangeCategory.TypeChanged, files["link-source.txt"].Category);
        Assert.False(files["added.txt"].Withheld);
        Assert.True(files[".env"].Withheld);
        Assert.True(files["notes.txt"].Withheld);
        Assert.Equal("secret-notes.txt", files["notes.txt"].PreviousPath);
        Assert.True(files["my-secret.txt"].Withheld);
        Assert.Equal(result.Data!.Select(file => file.Path).Order(StringComparer.Ordinal), result.Data!.Select(file => file.Path));
    }

    /// <summary>Asynchronously classifies changed files as code, test, or benchmark from their current path.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ListChangedFilesAsyncClassifiesChangedFilesByPath()
    {
        var result = await fixture.CreateService().ListChangedFilesAsync(fixture.CompletedRunId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var files = result.Data!.ToDictionary(file => file.Path, StringComparer.Ordinal);
        Assert.Equal(ChangedFileKind.Test, files["tests/Foo.Tests/FooTests.cs"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/bench/Sort.cs"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/Sorting.Benchmarks/Run.cs"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/Sorting.Benchmark/Run.cs"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/benchmark/Run.py"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/BENCHMARKS/run.rs"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/SortBenchmark.cs"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/SortBenchmarks.cs"].Kind);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/sort_bench.rs"].Kind);
        Assert.Equal(ChangedFileKind.Test, files["tests/bench/Sort.cs"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["src/Widget.cs"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["package.json"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["src/bench/Dockerfile"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["src/bench/schema.proto"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["src/bench/query.graphql"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["src/bench/App.vue"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["src/bench/Makefile"].Kind);
        Assert.Equal(ChangedFileKind.Code, files["src/bench/notes.md"].Kind);

        Assert.True(files[".env"].Withheld);
        Assert.Equal(ChangedFileKind.Code, files[".env"].Kind);
        Assert.True(files["tests/Foo.Tests/SecretTests.cs"].Withheld);
        Assert.Equal(ChangedFileKind.Test, files["tests/Foo.Tests/SecretTests.cs"].Kind);
        Assert.True(files["src/bench/SecretBenchmark.cs"].Withheld);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/bench/SecretBenchmark.cs"].Kind);

        Assert.Equal(SnapshotChangeCategory.Deleted, files["src/bench/DeletedBench.cs"].Category);
        Assert.Equal(ChangedFileKind.Benchmark, files["src/bench/DeletedBench.cs"].Kind);
        Assert.Equal(SnapshotChangeCategory.Renamed, files["src/RenamedTarget.cs"].Category);
        Assert.Equal("tests/RenamedSourceTests.cs", files["src/RenamedTarget.cs"].PreviousPath);
        Assert.Equal(ChangedFileKind.Code, files["src/RenamedTarget.cs"].Kind);
    }

    /// <summary>Asynchronously fails both operations for an unknown run and for a run that has not completed.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnknownAndIncompleteRunsFailWithStableCodes()
    {
        var service = fixture.CreateService();
        var token = TestContext.Current.CancellationToken;

        var unknownList = await service.ListChangedFilesAsync(Guid.NewGuid(), token);
        var unknownRead = await service.ReadFileAsync(Guid.NewGuid(), "added.txt", RunFileSide.After, null, token);
        var pendingList = await service.ListChangedFilesAsync(fixture.PendingRunId, token);
        var pendingRead = await service.ReadFileAsync(fixture.PendingRunId, "added.txt", RunFileSide.After, null, token);

        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(unknownList.Errors).Code);
        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(unknownRead.Errors).Code);
        Assert.Equal(AnalysisErrorCode.RunNotCompleted, Assert.Single(pendingList.Errors).Code);
        Assert.Equal(AnalysisErrorCode.RunNotCompleted, Assert.Single(pendingRead.Errors).Code);
    }

    /// <summary>Asynchronously reads an added file: absent before, and every line changed after.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AddedFileIsAbsentBeforeAndFullyChangedAfter()
    {
        var before = await ReadAsync("added.txt", RunFileSide.Before);
        var after = await ReadAsync("added.txt", RunFileSide.After);

        Assert.Equal(RunFileState.Absent, before.State);
        Assert.Null(before.Text);
        Assert.Null(before.ChangedLines);
        Assert.Equal(RunFileState.Available, after.State);
        Assert.Equal(SnapshotChangeCategory.Added, after.Category);
        Assert.Equal("added 1\nadded 2", after.Text);
        Assert.Equal([new RunLineRange(1, 2)], after.ChangedLines);
        Assert.False(after.ExceededAnalysisBlobLimit);
    }

    /// <summary>Asynchronously reads a modified file on both sides with merged changed-line ranges on the after side.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ModifiedFileReturnsBothSidesAndChangedRanges()
    {
        var before = await ReadAsync("modified.txt", RunFileSide.Before);
        var after = await ReadAsync("modified.txt", RunFileSide.After);

        Assert.Equal("one\ntwo\nthree\nfour\nfive", before.Text);
        Assert.Null(before.ChangedLines);
        Assert.Equal("one\nTWO\nthree\nFOUR\nFIVE", after.Text);
        Assert.Equal([new RunLineRange(2, 2), new RunLineRange(4, 5)], after.ChangedLines);
    }

    /// <summary>Asynchronously reads a deleted file as available before and absent after.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DeletedFileIsAvailableBeforeAndAbsentAfter()
    {
        var before = await ReadAsync("removed.txt", RunFileSide.Before);
        var after = await ReadAsync("removed.txt", RunFileSide.After);

        Assert.Equal("to be removed", before.Text);
        Assert.Equal(SnapshotChangeCategory.Deleted, before.Category);
        Assert.Equal(RunFileState.Absent, after.State);
        Assert.Null(after.ChangedLines);
    }

    /// <summary>Asynchronously reads the before side of a renamed file under its original path and under its new path.</summary>
    /// <param name="beforePath">The path used to request the before side.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("kept.txt")]
    [InlineData("renamed.txt")]
    public async Task RenamedFileBeforeSideResolvesFromOriginalOrNewPath(string beforePath)
    {
        var before = await ReadAsync(beforePath, RunFileSide.Before);

        Assert.Equal(RunFileState.Available, before.State);
        Assert.Equal("renamed.txt", before.Path);
        Assert.Equal("kept.txt", before.PreviousPath);
        Assert.Equal("kept 1\nkept 2\nkept 3\nkept 4", before.Text);
    }

    /// <summary>Asynchronously reads the after side of a renamed file only under its new path.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task RenamedFileAfterSideResolvesOnlyFromNewPath()
    {
        var after = await ReadAsync("renamed.txt", RunFileSide.After);
        var byOriginal = await fixture.CreateService().ReadFileAsync(
            fixture.CompletedRunId, "kept.txt", RunFileSide.After, null, TestContext.Current.CancellationToken);

        Assert.Equal("kept 1\nkept 2\nEDITED 3\nkept 4", after.Text);
        Assert.Equal([new RunLineRange(3, 3)], after.ChangedLines);
        Assert.Equal(AnalysisErrorCode.FileNotInRun, Assert.Single(byOriginal.Errors).Code);
    }

    /// <summary>Asynchronously keeps a path that is one entry's original path and another entry's new path distinct per side.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PathThatIsOneRenamesSourceAndAnothersTargetResolvesPerSide()
    {
        var service = fixture.CreateService();
        var token = TestContext.Current.CancellationToken;

        var before = await service.ReadFileAsync(fixture.CollisionRunId, "swap-a.txt", RunFileSide.Before, null, token);
        var after = await service.ReadFileAsync(fixture.CollisionRunId, "swap-a.txt", RunFileSide.After, null, token);

        Assert.Equal("swap-b.txt", before.Data!.Path);
        Assert.Equal("alpha 1\nalpha 2\nalpha 3\nalpha 4", before.Data.Text);
        Assert.Equal("swap-a.txt", after.Data!.Path);
        Assert.Equal("swap-c.txt", after.Data.PreviousPath);
        Assert.Equal("gamma 1\ngamma 2\ngamma 3\ngamma 4", after.Data.Text);
    }

    /// <summary>Asynchronously reads both sides of a file that changed type to a symbolic link.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TypeChangedFileReturnsBothSides()
    {
        var before = await ReadAsync("link-source.txt", RunFileSide.Before);
        var after = await ReadAsync("link-source.txt", RunFileSide.After);

        Assert.Equal(SnapshotChangeCategory.TypeChanged, before.Category);
        Assert.Equal("link source", before.Text);
        Assert.Equal("renamed.txt", after.Text);
        Assert.Equal([new RunLineRange(1, 1)], after.ChangedLines);
    }

    /// <summary>Asynchronously reports a submodule entry as unavailable without reading any Git object.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GitlinkEntryIsUnavailableWithoutCatFile()
    {
        var runner = new RecordingGitBinaryCommandRunner();

        var result = await fixture.CreateService(runner).ReadFileAsync(
            fixture.CompletedRunId, "libs/engine", RunFileSide.After, null, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(RunFileState.Unavailable, result.Data!.State);
        Assert.Null(result.Data.Text);
        Assert.Empty(runner.Commands);
    }

    /// <summary>Asynchronously reports NUL and invalid UTF-8 blobs as binary.</summary>
    /// <param name="path">The file path.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("binary.bin")]
    [InlineData("invalid.txt")]
    public async Task NonTextBlobsAreBinary(string path)
    {
        var after = await ReadAsync(path, RunFileSide.After);

        Assert.Equal(RunFileState.Binary, after.State);
        Assert.Null(after.Text);
        Assert.Null(after.ChangedLines);
    }

    /// <summary>Asynchronously flags a file above the analysis bound but within the file-access cap.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FileAboveAnalysisBoundIsAvailableAndFlagged()
    {
        var big = await ReadAsync("big.txt", RunFileSide.After);
        var small = await ReadAsync("added.txt", RunFileSide.After);

        Assert.Equal(RunFileState.Available, big.State);
        Assert.True(big.ExceededAnalysisBlobLimit);
        Assert.Equal(3_000, big.Text!.Split('\n').Length);
        Assert.Equal([new RunLineRange(1, 3_000)], big.ChangedLines);
        Assert.False(small.ExceededAnalysisBlobLimit);
    }

    /// <summary>Asynchronously uses the configured analysis bound to decide the exceeded flag.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExceededFlagFollowsTheConfiguredAnalysisBound()
    {
        var options = new FrozenGitTreeReaderOptions { MaximumBlobBytes = 8 };

        var result = await fixture.CreateService(options: options).ReadFileAsync(
            fixture.CompletedRunId, "added.txt", RunFileSide.After, null, TestContext.Current.CancellationToken);

        Assert.Equal(RunFileState.Available, result.Data!.State);
        Assert.True(result.Data.ExceededAnalysisBlobLimit);
    }

    /// <summary>Asynchronously reports a file above 512 KB as too large and flagged.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FileAboveFileAccessCapIsTooLarge()
    {
        var huge = await ReadAsync("huge.txt", RunFileSide.After);

        Assert.Equal(RunFileState.TooLarge, huge.State);
        Assert.Null(huge.Text);
        Assert.Null(huge.ChangedLines);
        Assert.True(huge.ExceededAnalysisBlobLimit);
    }

    /// <summary>Asynchronously withholds a file when its path or its previous path is restricted, on both sides.</summary>
    /// <param name="path">The restricted entry's new path.</param>
    /// <param name="side">The side to read.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(".env", RunFileSide.After)]
    [InlineData(".env", RunFileSide.Before)]
    [InlineData("notes.txt", RunFileSide.After)]
    [InlineData("secret-notes.txt", RunFileSide.Before)]
    [InlineData("my-secret.txt", RunFileSide.After)]
    [InlineData("plain.txt", RunFileSide.Before)]
    public async Task RestrictedPathOrPreviousPathIsWithheld(string path, RunFileSide side)
    {
        var content = await ReadAsync(path, side);

        Assert.Equal(RunFileState.Withheld, content.State);
        Assert.Null(content.Text);
        Assert.Null(content.ChangedLines);
    }

    /// <summary>Asynchronously replaces secret-matching lines with the redaction marker and counts them.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SecretLinesAreRedactedAndCounted()
    {
        var content = await ReadAsync("config.txt", RunFileSide.After);

        Assert.Equal(RunFileState.Available, content.State);
        Assert.Equal(1, content.RedactedLineCount);
        Assert.Equal("name = demo\n«redacted: aws access key id»\nmode = 1", content.Text);
        Assert.DoesNotContain("AKIA", content.Text, StringComparison.Ordinal);
    }

    /// <summary>Asynchronously splits lines with the frozen reader's rule, dropping carriage returns and the final newline.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task LinesSplitLikeTheFrozenReader()
    {
        var content = await ReadAsync("crlf.txt", RunFileSide.After);

        Assert.Equal("crlf a\ncrlf b", content.Text);
    }

    /// <summary>Asynchronously reports a blob that is no longer in the repository as unavailable.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MissingBlobIsUnavailable()
    {
        var content = await ReadAsync("gone.txt", RunFileSide.After);

        Assert.Equal(RunFileState.Unavailable, content.State);
        Assert.Null(content.Text);
    }

    /// <summary>Asynchronously rejects a path that is neither changed nor cited.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnchangedPathWithoutCitationIsNotInRun()
    {
        var result = await fixture.CreateService().ReadFileAsync(
            fixture.CompletedRunId, "unchanged.txt", RunFileSide.After, null, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(AnalysisErrorCode.FileNotInRun, Assert.Single(result.Errors).Code);
    }

    /// <summary>Asynchronously reads an unchanged file through the blob its citation names.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnchangedCitedFileReadsTheCitedBlob()
    {
        var result = await fixture.CreateService().ReadFileAsync(
            fixture.CompletedRunId, "unchanged.txt", RunFileSide.After, fixture.BlobId("unchanged.txt"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(RunFileState.Available, result.Data!.State);
        Assert.Null(result.Data.Category);
        Assert.Null(result.Data.PreviousPath);
        Assert.Equal("unchanged 1\nunchanged 2", result.Data.Text);
        Assert.Empty(result.Data.ChangedLines!);
    }

    /// <summary>Asynchronously rejects a cited blob that is not part of the captured tree.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CitedBlobOutsideTheCapturedTreeIsRejected()
    {
        var result = await fixture.CreateService().ReadFileAsync(
            fixture.CompletedRunId, "unchanged.txt", RunFileSide.After, new string('1', 40), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(SnapshotErrorCode.ObjectNotCaptured, Assert.Single(result.Errors).Code);
    }

    /// <summary>Asynchronously keeps the size cap and binary detection for cited unchanged paths.</summary>
    /// <param name="path">The cited path to request.</param>
    /// <param name="blobSourcePath">The captured file whose blob the request cites.</param>
    /// <param name="expectedState">The expected file state.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("unchanged-huge.txt", "huge.txt", RunFileState.TooLarge)]
    [InlineData("unchanged-binary.bin", "binary.bin", RunFileState.Binary)]
    public async Task CitedUnchangedBlobsObserveCapAndBinaryDetection(string path, string blobSourcePath, RunFileState expectedState)
    {
        var result = await fixture.CreateService().ReadFileAsync(
            fixture.CompletedRunId, path, RunFileSide.After, fixture.BlobId(blobSourcePath), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedState, result.Data!.State);
        Assert.Null(result.Data.Text);
    }

    /// <summary>Asynchronously redacts secrets in a cited unchanged path.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CitedUnchangedBlobIsRedacted()
    {
        var result = await fixture.CreateService().ReadFileAsync(
            fixture.CompletedRunId, "unchanged-config.txt", RunFileSide.After, fixture.BlobId("config.txt"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(RunFileState.Available, result.Data!.State);
        Assert.Equal(1, result.Data.RedactedLineCount);
        Assert.DoesNotContain("AKIA", result.Data.Text, StringComparison.Ordinal);
    }

    /// <summary>Asynchronously withholds a cited unchanged file whose path is restricted without reading it.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CitedRestrictedFileIsWithheldWithoutReading()
    {
        var runner = new RecordingGitBinaryCommandRunner();

        var result = await fixture.CreateService(runner).ReadFileAsync(
            fixture.CompletedRunId, "config/credentials.json", RunFileSide.After, new string('1', 40), TestContext.Current.CancellationToken);

        Assert.Equal(RunFileState.Withheld, result.Data!.State);
        Assert.Empty(runner.Commands);
    }

    private async Task<RunFileContent> ReadAsync(string path, RunFileSide side)
    {
        var result = await fixture.CreateService().ReadFileAsync(fixture.CompletedRunId, path, side, null, TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess, string.Join(", ", result.Errors.Select(error => error.Code)));
        return result.Data!;
    }
}
