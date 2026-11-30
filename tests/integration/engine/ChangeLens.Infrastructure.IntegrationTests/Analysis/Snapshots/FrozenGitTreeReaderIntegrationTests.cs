using System.Globalization;
using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Snapshots.Services;
using ChangeLens.Core.Git.Constants;
using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.Git.Services;
using ChangeLens.Infrastructure.IntegrationTests.Git.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots;

/// <summary>
///     Verifies bounded frozen Git reads against real temporary repositories.
/// </summary>
public sealed class FrozenGitTreeReaderIntegrationTests
{
    /// <summary>
    ///     Asynchronously lists the captured tree and reads a blob returned by that listing.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ListTreeAsync_AndReadBlobAsync_UseCapturedTreeIdentity()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("second.txt", "second content\n", "add second file");
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var reader = OpenReader(repository, snapshot);

        var listingResult = await reader.ListTreeAsync(TestContext.Current.CancellationToken);
        Assert.True(listingResult.IsSuccess);
        var listing = Assert.IsType<FrozenGitTreeListing>(listingResult.Data);
        var file = Assert.Single(listing.Files, candidate => candidate.Path == "second.txt");

        var blobResult = await reader.ReadBlobAsync(file.ObjectId, TestContext.Current.CancellationToken);
        Assert.True(blobResult.IsSuccess);
        var blob = Assert.IsType<FrozenGitBlob>(blobResult.Data);
        Assert.Equal(["second content"], blob.Lines);
    }

    /// <summary>
    ///     Asynchronously reads a blob above the configured bound through an explicit larger bound and reports raw sizes either way.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_ExplicitBlobBound_ReadsBlobAboveConfiguredBoundAndReportsRawSize()
    {
        using var repository = new TemporaryGitRepository();
        var content = string.Concat(Enumerable.Repeat("line of text\n", 20));
        repository.CommitFile("sized.txt", content, "add sized file");
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var factory = new FrozenGitTreeReaderFactory(
            new GitCliCommandRunner(), new FrozenGitTreeReaderOptions { MaximumBlobBytes = 10 }, NullLoggerFactory.Instance);
        var key = Path.GetFullPath(repository.RootPath);
        var bounded = Assert.IsAssignableFrom<IFrozenGitTreeReader>(factory.Open(key, snapshot).Data);
        var widened = Assert.IsAssignableFrom<IFrozenGitTreeReader>(factory.Open(key, snapshot, 1_000).Data);
        var listing = await bounded.ListTreeAsync(TestContext.Current.CancellationToken);
        var objectId = listing.Data!.Files.Single(file => file.Path == "sized.txt").ObjectId;
        await widened.ListTreeAsync(TestContext.Current.CancellationToken);

        var boundedBlob = await bounded.ReadBlobAsync(objectId, TestContext.Current.CancellationToken);
        var widenedBlob = await widened.ReadBlobAsync(objectId, TestContext.Current.CancellationToken);

        Assert.Equal(FrozenGitBlobSkipReason.TooLarge, boundedBlob.Data!.SkipReason);
        Assert.Equal(content.Length, boundedBlob.Data.SizeInBytes);
        Assert.Equal(FrozenGitBlobSkipReason.None, widenedBlob.Data!.SkipReason);
        Assert.Equal(content.Length, widenedBlob.Data.SizeInBytes);
        Assert.Equal(20, widenedBlob.Data.Lines.Count);
    }

    /// <summary>
    ///     Rejects a non-positive explicit blob bound as an invalid snapshot.
    /// </summary>
    [Fact]
    public void Open_NonPositiveExplicitBlobBound_ReturnsInvalidSnapshot()
    {
        using var repository = new TemporaryGitRepository();
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var factory = new FrozenGitTreeReaderFactory(new GitCliCommandRunner(), new FrozenGitTreeReaderOptions(), NullLoggerFactory.Instance);

        var result = factory.Open(Path.GetFullPath(repository.RootPath), snapshot, 0);

        Assert.True(result.IsFailure);
        Assert.Equal(SnapshotErrorCode.InvalidSnapshot, Assert.Single(result.Errors).Code);
    }

    /// <summary>
    ///     Asynchronously reads tree blobs in one batch with text, binary, and oversized skips in request order.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobsAsync_ReturnsTextBinaryAndOversizedSkipsInRequestOrder()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("text.txt", "second content\n", "add text file");
        var binaryPath = Path.Combine(repository.RootPath, "binary.bin");
        File.WriteAllBytes(binaryPath, [0, 1, 2, 3]);
        repository.Stage("binary.bin");
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "add binary"]);
        var head = repository.Revision;
        var snapshot = CreateSnapshot(repository, head, head, []);
        var reader = OpenReader(repository, snapshot);
        var listingResult = await reader.ListTreeAsync(TestContext.Current.CancellationToken);
        Assert.True(listingResult.IsSuccess);
        var listing = Assert.IsType<FrozenGitTreeListing>(listingResult.Data);
        var textFile = listing.Files.Single(file => file.Path == "text.txt");
        var binaryFile = listing.Files.Single(file => file.Path == "binary.bin");
        var oversizedFile = new FrozenGitTreeFile("oversized.txt", textFile.ObjectId, long.MaxValue, "100644");

        var result = await ReadAllBlobsAsync(reader, [oversizedFile, textFile, oversizedFile, binaryFile, oversizedFile], TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var blobs = result.Data!;
        Assert.Equal(5, blobs.Count);
        Assert.Equal(FrozenGitBlobSkipReason.TooLarge, blobs[0].SkipReason);
        Assert.Equal(["second content"], blobs[1].Lines);
        Assert.Equal(FrozenGitBlobSkipReason.TooLarge, blobs[2].SkipReason);
        Assert.Equal(FrozenGitBlobSkipReason.Binary, blobs[3].SkipReason);
        Assert.Equal(FrozenGitBlobSkipReason.TooLarge, blobs[4].SkipReason);
    }

    /// <summary>
    ///     Asynchronously rejects a batch that names an object outside the captured tree or manifest.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobsAsync_ObjectNotCaptured_ReturnsValidationFailure()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("second.txt", "second content\n", "add second file");
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var reader = OpenReader(repository, snapshot);
        var requestedObjectId = new string('e', 40);

        var result = await ReadAllBlobsAsync(reader,
            [new FrozenGitTreeFile("missing.txt", requestedObjectId, 4, "100644")], TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.Validation, SnapshotErrorCode.ObjectNotCaptured);
    }

    /// <summary>
    ///     Asynchronously returns a stale failure when a batch names a captured object that the repository no longer has.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobsAsync_MissingCapturedObject_ReturnsStaleFailure()
    {
        using var repository = new TemporaryGitRepository();
        var missingObjectId = new string('f', 40);
        var snapshot = CreateSnapshot(
            repository,
            repository.Revision,
            repository.Revision,
            [new SnapshotManifestEntry("missing.txt", null, SnapshotChangeCategory.Added, "000000", "100644", new string('0', 40), missingObjectId)]);
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var reader = OpenReader(repository, snapshot, logger: logger);

        var result = await ReadAllBlobsAsync(reader,
            [new FrozenGitTreeFile("missing.txt", missingObjectId, 4, "100644")], TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.Conflict, SnapshotErrorCode.StaleObject);
        AssertWarning(logger, SnapshotErrorCode.StaleObject, repository.RootPath, missingObjectId);
    }

    /// <summary>
    ///     Asynchronously reads more files than one batch holds and returns every blob in request order.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobsAsync_MoreFilesThanOneBatch_ReturnsEveryBlobInRequestOrder()
    {
        using var repository = new TemporaryGitRepository();
        foreach (var number in Enumerable.Range(0, 600))
        {
            File.WriteAllText(Path.Combine(repository.RootPath, $"file-{number:D3}.txt"), $"content {number}\n");
        }

        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "add", "--all"]);
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "add many files"]);
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var reader = OpenReader(repository, snapshot);
        var listingResult = await reader.ListTreeAsync(TestContext.Current.CancellationToken);
        Assert.True(listingResult.IsSuccess);
        var files = listingResult.Data!.Files.Where(file => file.Path.StartsWith("file-", StringComparison.Ordinal)).Reverse().ToArray();

        var result = await ReadAllBlobsAsync(reader, files, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var blobs = result.Data!;
        Assert.Equal(600, blobs.Count);
        foreach (var (file, blob) in files.Zip(blobs))
        {
            Assert.Equal(file.ObjectId, blob.ObjectId);
            Assert.Equal([$"content {int.Parse(file.Path[5..8], CultureInfo.InvariantCulture)}"], blob.Lines);
        }
    }

    /// <summary>
    ///     Asynchronously reads blobs whose combined size exceeds one batch's output budget when the blob bound allows them.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobsAsync_BlobsOverBatchOutputBudget_ReadsEveryBlob()
    {
        using var repository = new TemporaryGitRepository();
        var line = new string('x', 63) + "\n";
        var content = string.Concat(Enumerable.Repeat(line, 17 * 1024 * 1024 / line.Length));
        File.WriteAllText(Path.Combine(repository.RootPath, "large-a.txt"), content);
        File.WriteAllText(Path.Combine(repository.RootPath, "large-b.txt"), content.Replace('x', 'y'));
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "add", "--all"]);
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "add large files"]);
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var runner = new CountingGitBinaryCommandRunner();
        var reader = OpenReader(repository, snapshot, new FrozenGitTreeReaderOptions { MaximumBlobBytes = 64 * 1024 * 1024 }, runner);
        var listingResult = await reader.ListTreeAsync(TestContext.Current.CancellationToken);
        Assert.True(listingResult.IsSuccess);
        var files = listingResult.Data!.Files.Where(file => file.Path.StartsWith("large-", StringComparison.Ordinal)).ToArray();

        var result = await ReadAllBlobsAsync(reader, files, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.All(result.Data!, blob => Assert.Equal(FrozenGitBlobSkipReason.None, blob.SkipReason));
        Assert.Equal(content.Length / line.Length, result.Data![0].Lines.Count);
        Assert.Equal(2, runner.BatchCount);
    }

    /// <summary>
    ///     Asynchronously reads the exact manifest blobs and returns their changed lines after worktree edits.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAndDiffAsync_IgnoreWorktreeEditsAfterCapture()
    {
        using var repository = new TemporaryGitRepository();
        var mergeBase = repository.Revision;
        repository.CommitFile("fixture.txt", "captured content\n", "change captured file");
        var head = repository.Revision;
        var entry = CreateEntry(repository, mergeBase, head, "fixture.txt", "fixture.txt");
        var reader = OpenReader(repository, CreateSnapshot(repository, mergeBase, head, [entry]));
        repository.WriteFile("fixture.txt", "worktree-only content\n");

        var blobResult = await reader.ReadBlobAsync(entry.HeadObjectId, TestContext.Current.CancellationToken);
        var diffResult = await reader.ReadBlobDiffAsync(entry, TestContext.Current.CancellationToken);

        Assert.True(blobResult.IsSuccess);
        Assert.Equal(["captured content"], Assert.IsType<FrozenGitBlob>(blobResult.Data).Lines);
        Assert.True(diffResult.IsSuccess);
        var diff = Assert.IsType<FrozenGitBlobDiff>(diffResult.Data);
        Assert.Equal(["captured content"], diff.AddedLines.Select(line => line.Content));
        Assert.Equal(["initial fixture content"], diff.RemovedLines.Select(line => line.Content));
    }

    /// <summary>
    ///     Asynchronously ignores a Git replace ref when reading a captured blob identity.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_IgnoresGitReplaceObject()
    {
        using var repository = new TemporaryGitRepository();
        var capturedRevision = repository.Revision;
        var capturedObjectId = ResolveBlob(repository, capturedRevision, "fixture.txt");
        repository.CommitFile("replacement.txt", "replacement content\n", "add replacement object");
        var replacementObjectId = ResolveBlob(repository, repository.Revision, "replacement.txt");
        var replaceResult = TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "replace", capturedObjectId, replacementObjectId]);
        Assert.Equal(0, replaceResult.ExitCode);

        var snapshot = CreateSnapshot(
            repository,
            repository.Revision,
            repository.Revision,
            [new SnapshotManifestEntry(
                "fixture.txt", null, SnapshotChangeCategory.Modified, "100644", "100644", capturedObjectId, capturedObjectId)]);
        var reader = OpenReader(repository, snapshot);

        var result = await reader.ReadBlobAsync(capturedObjectId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(["initial fixture content"], Assert.IsType<FrozenGitBlob>(result.Data).Lines);
    }

    /// <summary>
    ///     Asynchronously ignores inherited Git repository and object selectors for frozen reads.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_IgnoresInheritedGitRepositorySelectors()
    {
        using var repository = new TemporaryGitRepository("captured-repository");
        using var hostileRepository = new TemporaryGitRepository("hostile-repository");
        var revision = repository.Revision;
        var objectId = ResolveBlob(repository, revision, "fixture.txt");
        var snapshot = CreateSnapshot(
            repository,
            revision,
            revision,
            [new SnapshotManifestEntry("fixture.txt", null, SnapshotChangeCategory.Modified, "100644", "100644", objectId, objectId)]);
        var hostileGitDirectory = Path.Combine(hostileRepository.RootPath, ".git");
        var hostileSelectors = new Dictionary<string, string>
        {
            ["GIT_DIR"] = hostileGitDirectory,
            ["GIT_WORK_TREE"] = hostileRepository.RootPath,
            ["GIT_COMMON_DIR"] = hostileGitDirectory,
            ["GIT_INDEX_FILE"] = Path.Combine(hostileGitDirectory, "index"),
            ["GIT_OBJECT_DIRECTORY"] = Path.Combine(hostileGitDirectory, "objects"),
            ["GIT_ALTERNATE_OBJECT_DIRECTORIES"] = Path.Combine(hostileGitDirectory, "objects"),
            ["GIT_NAMESPACE"] = "hostile",
            ["GIT_SHALLOW_FILE"] = Path.Combine(hostileGitDirectory, "shallow"),
            ["GIT_CEILING_DIRECTORIES"] = hostileRepository.RootPath,
            ["GIT_DISCOVERY_ACROSS_FILESYSTEM"] = "0",
            ["GIT_NO_REPLACE_OBJECTS"] = "0",
            ["GIT_REPLACE_REF_BASE"] = "refs/replace/hostile/",
        };

        var runner = new GitCliCommandRunner(hostileSelectors);
        var reader = OpenReader(repository, snapshot, runner: runner);
        var result = await reader.ReadBlobAsync(objectId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(["initial fixture content"], Assert.IsType<FrozenGitBlob>(result.Data).Lines);
    }

    /// <summary>
    ///     Asynchronously returns a stale failure when a manifest identity is unavailable in the repository.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_MissingCapturedObject_ReturnsStaleFailure()
    {
        using var repository = new TemporaryGitRepository();
        var missingObjectId = new string('f', 40);
        var snapshot = CreateSnapshot(
            repository,
            repository.Revision,
            repository.Revision,
            [new SnapshotManifestEntry("missing.txt", null, SnapshotChangeCategory.Added, "000000", "100644", new string('0', 40), missingObjectId)]);
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var reader = OpenReader(repository, snapshot, logger: logger);

        var result = await reader.ReadBlobAsync(missingObjectId, TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.Conflict, SnapshotErrorCode.StaleObject);
        AssertWarning(logger, SnapshotErrorCode.StaleObject, repository.RootPath, missingObjectId);
    }

    /// <summary>
    ///     Asynchronously records a stable authorization code without exposing the requested object identity.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_ObjectNotCaptured_LogsStableCodeWithoutSensitiveValues()
    {
        using var repository = new TemporaryGitRepository();
        var requestedObjectId = new string('e', 40);
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var reader = OpenReader(repository, snapshot, logger: logger);

        var result = await reader.ReadBlobAsync(requestedObjectId, TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.Validation, SnapshotErrorCode.ObjectNotCaptured);
        AssertWarning(logger, SnapshotErrorCode.ObjectNotCaptured, repository.RootPath, requestedObjectId);
    }

    /// <summary>
    ///     Asynchronously records a decode failure with its stable code and no captured bytes.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ListTreeAsync_InvalidUtf8_LogsStableCodeWithoutCapturedBytes()
    {
        using var repository = new TemporaryGitRepository();
        var runner = CreateFixtureRunner("invalid-utf8");
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var reader = OpenReader(repository, snapshot, runner: runner, logger: logger);

        var result = await reader.ListTreeAsync(TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, SnapshotErrorCode.ReadFailed);
        AssertWarning(logger, SnapshotErrorCode.ReadFailed, repository.RootPath, "fixture");
    }

    /// <summary>
    ///     Asynchronously records a blob decode skip with its stable code and no blob content.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_InvalidUtf8_LogsStableCodeWithoutBlobContent()
    {
        using var repository = new TemporaryGitRepository();
        var invalidPath = Path.Combine(repository.RootPath, "invalid.txt");
        await File.WriteAllBytesAsync(invalidPath, [0xc3, 0x28], TestContext.Current.CancellationToken);
        repository.Stage("invalid.txt");
        TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "add invalid blob"]);

        var objectId = ResolveBlob(repository, repository.Revision, "invalid.txt");
        var snapshot = CreateSnapshot(
            repository,
            repository.Revision,
            repository.Revision,
            [new SnapshotManifestEntry(
                "invalid.txt", null, SnapshotChangeCategory.Added, "000000", "100644", new string('0', objectId.Length), objectId)]);
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var reader = OpenReader(repository, snapshot, logger: logger);

        var result = await reader.ReadBlobAsync(objectId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(FrozenGitBlobSkipReason.Binary, Assert.IsType<FrozenGitBlob>(result.Data).SkipReason);
        AssertWarning(logger, SnapshotErrorCode.ReadFailed, repository.RootPath, "(");
    }

    /// <summary>
    ///     Forwards a command failure without recording a duplicate reader warning.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_CommandFailure_ForwardsWithoutDuplicateReaderWarning()
    {
        using var repository = new TemporaryGitRepository();
        var objectId = ResolveBlob(repository, repository.Revision, "fixture.txt");
        var runner = new GitCliCommandRunner(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing-git"), []);
        var snapshot = CreateSnapshot(
            repository,
            repository.Revision,
            repository.Revision,
            [new SnapshotManifestEntry("fixture.txt", null, SnapshotChangeCategory.Modified, "100644", "100644", objectId, objectId)]);
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var reader = OpenReader(repository, snapshot, runner: runner, logger: logger);

        var result = await reader.ReadBlobAsync(objectId, TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, GitErrorCode.Unavailable);
        Assert.Empty(logger.Entries);
    }

    /// <summary>
    ///     Rejects malformed manifest object identities while retaining valid zero sentinels for one-sided entries.
    /// </summary>
    /// <param name="invalidObjectId">The malformed manifest identity.</param>
    [Theory]
    [InlineData("HEAD")]
    [InlineData("abc123")]
    [InlineData("--no-replace-objects")]
    [InlineData("000000000000000000000000000000000000000")]
    [InlineData("00000000000000000000000000000000000000000")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Open_InvalidManifestObjectIdentity_ReturnsValidationFailure(string invalidObjectId)
    {
        using var repository = new TemporaryGitRepository();
        var revision = repository.Revision;
        var objectId = ResolveBlob(repository, revision, "fixture.txt");
        var snapshot = CreateSnapshot(
            repository,
            revision,
            revision,
            [new SnapshotManifestEntry("fixture.txt", null, SnapshotChangeCategory.Modified, "100644", "100644", invalidObjectId, objectId)]);
        var result = OpenReaderResult(repository, snapshot);

        AssertFailure(result, ErrorType.Validation, SnapshotErrorCode.InvalidSnapshot);
    }

    /// <summary>
    ///     Rejects a snapshot whose repository and every captured identity use a non-Git hash length.
    /// </summary>
    [Fact]
    public void Open_InvalidShortRepositoryAndSnapshotIdentities_ReturnsValidationFailure()
    {
        using var repository = new TemporaryGitRepository();
        var invalidRevision = new string('a', 39);
        var snapshot = CreateSnapshot(
            repository,
            invalidRevision,
            invalidRevision,
            [new SnapshotManifestEntry(
                "fixture.txt",
                "fixture.txt",
                SnapshotChangeCategory.Modified,
                "100644",
                "100644",
                invalidRevision,
                invalidRevision)]);

        var result = OpenReaderResult(repository, snapshot);

        AssertFailure(result, ErrorType.Validation, SnapshotErrorCode.InvalidSnapshot);
    }

    /// <summary>
    ///     Accepts correctly-sized all-zero identities for added and deleted manifest entries.
    /// </summary>
    [Fact]
    public void Open_OneSidedManifestEntries_AcceptsZeroSentinels()
    {
        using var repository = new TemporaryGitRepository();
        var revision = repository.Revision;
        var objectId = ResolveBlob(repository, revision, "fixture.txt");
        var zero = new string('0', objectId.Length);
        var snapshot = CreateSnapshot(
            repository,
            revision,
            revision,
            [
                new SnapshotManifestEntry("added.txt", null, SnapshotChangeCategory.Added, zero[..6], "100644", zero, objectId),
                new SnapshotManifestEntry("fixture.txt", null, SnapshotChangeCategory.Deleted, "100644", zero[..6], objectId, zero),
            ]);

        var result = OpenReaderResult(repository, snapshot);

        Assert.True(result.IsSuccess);
    }

    /// <summary>
    ///     Asynchronously records binary and oversized content as explicit skip reasons.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadBlobAsync_RecordsBinaryAndOversizedReasons()
    {
        using var repository = new TemporaryGitRepository();
        repository.WriteFile("binary.bin", "before\n");
        repository.CommitFile("binary.bin", "before\n", "add binary seed");
        var binaryBase = repository.Revision;
        var binaryPath = Path.Combine(repository.RootPath, "binary.bin");
        await File.WriteAllBytesAsync(binaryPath, [0, 1, 2, 3], TestContext.Current.CancellationToken);
        repository.Stage("binary.bin");
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "binary update"]);
        var binaryHead = repository.Revision;
        var binaryEntry = CreateEntry(repository, binaryBase, binaryHead, "binary.bin", "binary.bin");

        var binaryReader = OpenReader(repository, CreateSnapshot(repository, binaryBase, binaryHead, [binaryEntry]));
        var binaryResult = await binaryReader.ReadBlobAsync(binaryEntry.HeadObjectId, TestContext.Current.CancellationToken);
        Assert.True(binaryResult.IsSuccess);
        Assert.Equal(FrozenGitBlobSkipReason.Binary, Assert.IsType<FrozenGitBlob>(binaryResult.Data).SkipReason);

        repository.CommitFile("large.txt", "123456789\n", "add large file");
        var largeEntry = CreateAddedEntry(repository, repository.Revision, "large.txt");
        var options = new FrozenGitTreeReaderOptions { MaximumBlobBytes = 5 };
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var largeReader = OpenReader(repository, CreateSnapshot(repository, binaryHead, repository.Revision, [largeEntry]), options, logger: logger);
        var largeResult = await largeReader.ReadBlobAsync(largeEntry.HeadObjectId, TestContext.Current.CancellationToken);

        Assert.True(largeResult.IsSuccess);
        Assert.Equal(FrozenGitBlobSkipReason.TooLarge, Assert.IsType<FrozenGitBlob>(largeResult.Data).SkipReason);
        AssertWarning(logger, SnapshotErrorCode.ReadFailed, repository.RootPath);
    }

    /// <summary>
    ///     Asynchronously enforces the configured tree and history commit bounds.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ListTreeAsync_AndReadHistoryAsync_EnforceConfiguredBounds()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("second.txt", "second\n", "second");
        repository.CommitFile("third.txt", "third\n", "third");
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var reader = OpenReader(repository, snapshot, new FrozenGitTreeReaderOptions
        {
            MaximumTreeFiles = 1,
            MaximumHistoryCommits = 1,
        });

        var treeResult = await reader.ListTreeAsync(TestContext.Current.CancellationToken);
        var historyResult = await reader.ReadHistoryAsync(TestContext.Current.CancellationToken);

        Assert.True(treeResult.IsSuccess);
        Assert.True(Assert.IsType<FrozenGitTreeListing>(treeResult.Data).WasTruncated);
        Assert.True(historyResult.IsSuccess);
        var history = Assert.IsType<FrozenGitHistoryScan>(historyResult.Data);
        Assert.Equal(1, history.CommitsInspected);
        Assert.True(history.WasTruncated);
    }

    /// <summary>
    ///     Asynchronously ignores a history commit that touches more paths than the configured cap.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ReadHistoryAsync_SkipsCommitThatTouchesTooManyPaths()
    {
        using var repository = new TemporaryGitRepository();
        var paths = Enumerable.Range(0, 3).Select(index => $"bulk-{index}.txt").ToArray();
        foreach (var path in paths)
        {
            repository.WriteFile(path, "bulk\n");
        }

        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "add", "--", "."]);
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "bulk change"]);
        var snapshot = CreateSnapshot(repository, repository.Revision, repository.Revision, []);
        var logger = new RecordingLogger<FrozenGitTreeReader>();
        var reader = OpenReader(repository, snapshot, new FrozenGitTreeReaderOptions
        {
            MaximumHistoryCommits = 1,
            MaximumHistoryPathsPerCommit = 2,
        }, logger: logger);

        var result = await reader.ReadHistoryAsync(TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var history = Assert.IsType<FrozenGitHistoryScan>(result.Data);
        Assert.Equal(1, history.CommitsInspected);
        Assert.Equal(1, history.OversizedCommitsSkipped);
        Assert.Empty(history.Commits);
        AssertWarning(logger, SnapshotErrorCode.ReadFailed, repository.RootPath);
    }

    /// <summary>
    ///     Asynchronously consumes each batch before starting the next Git process and honors cancellation at the boundary.
    /// </summary>
    /// <param name="cancel">Whether to cancel after consuming the first batch.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadBlobsAsync_ConsumesBeforeNextProcess(bool cancel)
    {
        using var repository = new TemporaryGitRepository();
        var runner = new CountingGitBinaryCommandRunner();
        var reader = OpenReader(repository, CreateSnapshot(repository, repository.Revision, repository.Revision, []), runner: runner);
        var listing = await reader.ListTreeAsync(TestContext.Current.CancellationToken);
        var file = listing.Data!.Files[0];
        var files = Enumerable.Repeat(file, 600).ToArray();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var consumed = 0;

        var operation = reader.ReadBlobsAsync(files, (_, blob) =>
        {
            Assert.Equal(consumed / 256 + 1, runner.BatchCount);
            Assert.Equal(["initial fixture content"], blob.Lines);
            consumed++;
            if (cancel && consumed == 256)
            {
                cancellation.Cancel();
            }
        }, cancellation.Token);

        if (cancel)
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation);
            Assert.Equal(256, consumed);
            Assert.Equal(1, runner.BatchCount);
        }
        else
        {
            Assert.True((await operation).IsSuccess);
            Assert.Equal(600, consumed);
            Assert.Equal(3, runner.BatchCount);
        }
    }

    /// <summary>
    ///     Asynchronously validates all identities before consuming content and preserves failures from later batches.
    /// </summary>
    /// <param name="captured">Whether the unavailable object is captured in the manifest.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadBlobsAsync_LaterUnavailableObject_PreservesFailure(bool captured)
    {
        using var repository = new TemporaryGitRepository();
        var missingId = new string('f', 40);
        SnapshotManifestEntry[] entries = captured
            ? [new("missing.txt", null, SnapshotChangeCategory.Added, "000000", "100644", new string('0', 40), missingId)]
            : [];
        var runner = new CountingGitBinaryCommandRunner();
        var reader = OpenReader(repository, CreateSnapshot(repository, repository.Revision, repository.Revision, entries), runner: runner);
        var listing = await reader.ListTreeAsync(TestContext.Current.CancellationToken);
        FrozenGitTreeFile[] files = [.. Enumerable.Repeat(listing.Data!.Files[0], 256), new("missing.txt", missingId, 4, "100644")];
        var consumed = 0;

        var result = await reader.ReadBlobsAsync(files, (_, _) => consumed++, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(captured ? SnapshotErrorCode.StaleObject : SnapshotErrorCode.ObjectNotCaptured, Assert.Single(result.Errors).Code);
        Assert.Equal(captured ? 256 : 0, consumed);
        Assert.Equal(captured ? 2 : 0, runner.BatchCount);
    }

    private static async Task<Result<IReadOnlyList<FrozenGitBlob>>> ReadAllBlobsAsync(
        IFrozenGitTreeReader reader, IReadOnlyList<FrozenGitTreeFile> files, CancellationToken cancellationToken)
    {
        var blobs = new List<FrozenGitBlob>();
        var result = await reader.ReadBlobsAsync(files, (_, blob) => blobs.Add(blob), cancellationToken);
        return result.IsFailure
            ? Result.ErrorFromResult<IReadOnlyList<FrozenGitBlob>>(result)
            : Result.Success<IReadOnlyList<FrozenGitBlob>>(blobs);
    }

    private static IFrozenGitTreeReader OpenReader(
        TemporaryGitRepository repository,
        SnapshotManifest snapshot,
        FrozenGitTreeReaderOptions? options = null,
        IGitBinaryCommandRunner? runner = null,
        ILogger<FrozenGitTreeReader>? logger = null)
    {
        var result = OpenReaderResult(repository, snapshot, options, runner, logger);
        Assert.True(result.IsSuccess);
        return Assert.IsAssignableFrom<IFrozenGitTreeReader>(result.Data);
    }

    private static Result<IFrozenGitTreeReader> OpenReaderResult(
        TemporaryGitRepository repository,
        SnapshotManifest snapshot,
        FrozenGitTreeReaderOptions? options = null,
        IGitBinaryCommandRunner? runner = null,
        ILogger<FrozenGitTreeReader>? logger = null)
    {
        var key = Path.GetFullPath(repository.RootPath);
        return new FrozenGitTreeReaderFactory(
            runner ?? new GitCliCommandRunner(), options ?? new FrozenGitTreeReaderOptions(),
            logger is null ? NullLoggerFactory.Instance : new RecordingLoggerFactory(logger)).Open(key, snapshot);
    }

    private static GitCliCommandRunner CreateFixtureRunner(string mode) =>
        new(
            Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            [Path.Combine(AppContext.BaseDirectory, "ChangeLens.GitProcessFixture.dll")],
            new Dictionary<string, string> { ["CHANGELENS_GIT_FIXTURE_MODE"] = mode });

    private static void AssertWarning<T>(
        RecordingLogger<T> logger,
        string errorCode,
        string sensitivePath,
        string? sensitiveValue = null)
    {
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(errorCode, entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(sensitivePath, entry.Message, StringComparison.Ordinal);
        if (sensitiveValue is not null)
        {
            Assert.DoesNotContain(sensitiveValue, entry.Message, StringComparison.Ordinal);
        }
    }

    private static SnapshotManifest CreateSnapshot(
        TemporaryGitRepository repository,
        string mergeBase,
        string head,
        IReadOnlyList<SnapshotManifestEntry> entries) =>
        new(Guid.NewGuid(), new string('a', 64), Path.GetFullPath(repository.RootPath), "fixture", head, head, mergeBase, entries);

    private static SnapshotManifestEntry CreateEntry(
        TemporaryGitRepository repository,
        string mergeBase,
        string head,
        string mergeBasePath,
        string headPath)
    {
        var mergeBaseObjectId = ResolveBlob(repository, mergeBase, mergeBasePath);
        var headObjectId = ResolveBlob(repository, head, headPath);
        return new SnapshotManifestEntry(
            headPath, mergeBasePath, SnapshotChangeCategory.Modified, "100644", "100644", mergeBaseObjectId, headObjectId);
    }

    private static SnapshotManifestEntry CreateAddedEntry(
        TemporaryGitRepository repository,
        string head,
        string path)
    {
        var headObjectId = ResolveBlob(repository, head, path);
        var objectLength = headObjectId.Length;
        return new SnapshotManifestEntry(
            path, null, SnapshotChangeCategory.Added, new string('0', 6), "100644", new string('0', objectLength), headObjectId);
    }

    private static string ResolveBlob(TemporaryGitRepository repository, string revision, string path)
    {
        var output = TemporaryGitRepository.RunGit(["-C", repository.RootPath, "rev-parse", $"{revision}:{path}"]);
        Assert.Equal(0, output.ExitCode);
        return output.StandardOutput.Trim();
    }

    private static void AssertFailure<T>(Result<T> result, ErrorType type, string code)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(type, error.Type);
        Assert.Equal(code, error.Code);
    }
}
