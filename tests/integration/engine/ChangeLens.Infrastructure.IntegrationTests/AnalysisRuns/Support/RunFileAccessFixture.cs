using ChangeLens.Core.Analysis.ContextPolicy.Models;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Snapshots.Services;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.AnalysisRuns.Services;
using ChangeLens.Core.Comparisons.Services;
using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Infrastructure.Git.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;

/// <summary>
///     Builds one real Git repository with a committed change of every kind, captures its snapshot into a real run store, and
///     completes the run so file-access tests read frozen manifest rows and real blobs.
/// </summary>
public sealed class RunFileAccessFixture : IAsyncLifetime
{
    internal const string EditedFileBase = "one\ntwo\nthree\nfour\nfive\n";
    internal const string EditedFileHead = "one\nTWO\nthree\nFOUR\nFIVE\n";
    internal const string AwsKeyLine = "key = AKIAIOSFODNN7EXAMPLE";

    private TemporaryGitRepository? _repository;
    private AnalysisRunStoreTestFixture? _store;

    internal TemporaryGitRepository Repository => this._repository!;

    internal AnalysisRunStoreTestFixture Store => this._store!;

    internal Guid CompletedRunId { get; private set; }

    internal Guid PendingRunId { get; private set; }

    internal Guid CollisionRunId { get; private set; }

    internal string GoneBlobId { get; private set; } = string.Empty;

    /// <summary>Asynchronously builds the repository, captures it, and completes the run.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async ValueTask InitializeAsync()
    {
        var repository = new TemporaryGitRepository();
        this._repository = repository;
        repository.CommitFile("modified.txt", EditedFileBase, "add modified");
        repository.CommitFile("removed.txt", "to be removed\n", "add removed");
        repository.CommitFile("kept.txt", "kept 1\nkept 2\nkept 3\nkept 4\n", "add kept");
        repository.CommitFile("link-source.txt", "link source\n", "add link source");
        repository.CommitFile("swap-a.txt", "alpha 1\nalpha 2\nalpha 3\nalpha 4\n", "add swap a");
        repository.CommitFile("swap-c.txt", "gamma 1\ngamma 2\ngamma 3\ngamma 4\n", "add swap c");
        repository.CommitFile("secret-notes.txt", "notes 1\nnotes 2\nnotes 3\nnotes 4\n", "add secret notes");
        repository.CommitFile("plain.txt", "plain 1\nplain 2\nplain 3\nplain 4\n", "add plain");
        repository.CommitFile("unchanged.txt", "unchanged 1\nunchanged 2\n", "add unchanged");
        repository.CommitFile("src/bench/DeletedBench.cs", "class DeletedBench {}\n", "add deleted benchmark");
        repository.CommitFile("tests/RenamedSourceTests.cs", "class RenamedSourceTests {}\n", "add renamed test");
        repository.CreateLocalBranch("topic");

        repository.CommitFile("modified.txt", EditedFileHead, "edit modified");
        repository.Remove("removed.txt");
        repository.Move("kept.txt", "renamed.txt");
        repository.WriteFile("renamed.txt", "kept 1\nkept 2\nEDITED 3\nkept 4\n");
        repository.Stage("renamed.txt");
        repository.ReplaceWithSymbolicLink("link-source.txt", "renamed.txt");
        repository.WriteFile("swap-a.txt", "gamma 1\ngamma 2\ngamma 3\ngamma 4\n");
        repository.Stage("swap-a.txt");
        repository.WriteFile("swap-b.txt", "alpha 1\nalpha 2\nalpha 3\nalpha 4\n");
        repository.Stage("swap-b.txt");
        repository.Move("secret-notes.txt", "notes.txt");
        repository.Move("plain.txt", "my-secret.txt");
        repository.CommitFile("added.txt", "added 1\nadded 2\n", "mixed changes");
        repository.CommitFile(".env", "TOKEN=value\n", "add env");
        repository.CommitFile("crlf.txt", "crlf a\r\ncrlf b\r\n", "add crlf");
        repository.CommitFile("config.txt", $"name = demo\n{AwsKeyLine}\nmode = 1\n", "add config");
        repository.CommitFile("big.txt", string.Concat(Enumerable.Repeat("a line of moderately sized text\n", 3_000)), "add big");
        repository.CommitFile("huge.txt", string.Concat(Enumerable.Repeat("a line of moderately sized text\n", 20_000)), "add huge");
        repository.CommitBinaryFileAtHead("binary.bin", [0, 1, 2, 3]);
        repository.CommitBinaryFileAtHead("invalid.txt", [0xC3, 0x28]);
        repository.CommitFile("gone.txt", "this blob disappears\n", "add gone");
        StageClassificationFiles(repository);
        var baseRevision = TemporaryGitRepository.RunGit(["-C", repository.RootPath, "rev-parse", "topic"]).StandardOutput.Trim();
        TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "update-index", "--add", "--cacheinfo", $"160000,{baseRevision},libs/engine"]);
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "add gitlink"]);

        var headRevision = repository.Revision;
        var targetRevision = baseRevision;
        var store = await AnalysisRunStoreTestFixture.CreateAsync();
        this._store = store;
        await store.SeedRepositoryAsync(repository.RootPath);
        this.CompletedRunId = await this.CompleteRunAsync(repository, store, headRevision, targetRevision);
        this.CollisionRunId = await this.CompleteCollisionRunAsync(repository, store, headRevision, targetRevision);
        this.PendingRunId = await AcceptRunAsync(repository, store, headRevision, targetRevision);

        this.GoneBlobId = this.BlobId("gone.txt");
        var objectFile = Path.Combine(repository.RootPath, ".git", "objects", this.GoneBlobId[..2], this.GoneBlobId[2..]);
        File.SetAttributes(objectFile, FileAttributes.Normal);
        File.Delete(objectFile);
    }

    /// <summary>Asynchronously disposes the run store and repository.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async ValueTask DisposeAsync()
    {
        if (this._store is not null)
        {
            await this._store.DisposeAsync();
        }

        this._repository?.Dispose();
    }

    internal string BlobId(string path) =>
        TemporaryGitRepository.RunGit(["-C", this.Repository.RootPath, "rev-parse", $"HEAD:{path}"]).StandardOutput.Trim();

    internal RunFileAccessService CreateService(IGitBinaryCommandRunner? runner = null, FrozenGitTreeReaderOptions? options = null)
    {
        var readerOptions = options ?? new FrozenGitTreeReaderOptions();
        var factory = new FrozenGitTreeReaderFactory(runner ?? new GitCliCommandRunner(), readerOptions, NullLoggerFactory.Instance);
        return new RunFileAccessService(
            this.Store.Store, factory, readerOptions, new ContextPolicyOptions(), NullLogger<RunFileAccessService>.Instance);
    }

    private static async Task<Guid> AcceptRunAsync(
        TemporaryGitRepository repository, AnalysisRunStoreTestFixture store, string headRevision, string targetRevision)
    {
        var acceptance = new AnalysisRunAcceptance(
            repository.RootPath, "repository", repository.RootPath, headRevision, "refs/heads/topic", targetRevision,
            new string('f', 64), null, 1_000);
        var outcome = await store.Store.CreateOrReturnActiveAsync(acceptance, CancellationToken.None);
        return outcome.Data!.RunId!.Value;
    }

    private async Task<Guid> CompleteCollisionRunAsync(
        TemporaryGitRepository repository, AnalysisRunStoreTestFixture store, string headRevision, string targetRevision)
    {
        var runId = await AcceptRunAsync(repository, store, headRevision, targetRevision);
        await store.Store.TakeNextPendingAsync(CancellationToken.None);
        string Blob(string revision, string path) =>
            TemporaryGitRepository.RunGit(["-C", repository.RootPath, "rev-parse", $"{revision}:{path}"]).StandardOutput.Trim();
        SnapshotManifestEntry[] entries =
        [
            new(
                "swap-a.txt", "swap-c.txt", SnapshotChangeCategory.Renamed, "100644", "100644",
                Blob("topic", "swap-c.txt"), Blob("HEAD", "swap-a.txt")),
            new(
                "swap-b.txt", "swap-a.txt", SnapshotChangeCategory.Renamed, "100644", "100644",
                Blob("topic", "swap-a.txt"), Blob("HEAD", "swap-b.txt")),
        ];
        var manifest = new SnapshotManifest(
            Guid.NewGuid(), new string('d', 64), repository.RootPath, "refs/heads/topic", targetRevision, headRevision, targetRevision, entries);
        await store.Store.CommitCaptureAsync(
            runId, new SnapshotCapture(manifest, new ExcludedUncommittedCounts(0, 0, 0, 0, 0)), 2_000, CancellationToken.None);
        await store.Store.CommitTerminalAsync(
            runId, new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 3_000, null, null), null, CancellationToken.None);
        return runId;
    }

    private async Task<Guid> CompleteRunAsync(
        TemporaryGitRepository repository, AnalysisRunStoreTestFixture store, string headRevision, string targetRevision)
    {
        var runId = await AcceptRunAsync(repository, store, headRevision, targetRevision);
        await store.Store.TakeNextPendingAsync(CancellationToken.None);
        var capture = new GitSnapshotCaptureService(
            new GitCliCommandRunner(), new ComparisonFileSummaryComposer(), NullLogger<GitSnapshotCaptureService>.Instance);
        var captured = await capture.CaptureAsync(
            new SnapshotCaptureRequest(runId, repository.RootPath, repository.RootPath, "refs/heads/topic", targetRevision, headRevision),
            CancellationToken.None);
        if (!captured.IsSuccess)
        {
            throw new InvalidOperationException("The fixture snapshot could not be captured.");
        }

        await store.Store.CommitCaptureAsync(runId, captured.Data!, 2_000, CancellationToken.None);
        await store.Store.CommitTerminalAsync(
            runId, new AnalysisTerminalSummary(AnalysisTerminalKind.Completed, 3_000, null, null), null, CancellationToken.None);
        return runId;
    }

    private static void StageClassificationFiles(TemporaryGitRepository repository)
    {
        string[] paths =
        [
            "tests/Foo.Tests/FooTests.cs",
            "src/bench/Sort.cs",
            "src/Sorting.Benchmarks/Run.cs",
            "src/Sorting.Benchmark/Run.cs",
            "src/benchmark/Run.py",
            "src/BENCHMARKS/run.rs",
            "src/SortBenchmark.cs",
            "src/SortBenchmarks.cs",
            "src/sort_bench.rs",
            "tests/bench/Sort.cs",
            "src/Widget.cs",
            "package.json",
            "src/bench/Dockerfile",
            "src/bench/schema.proto",
            "src/bench/query.graphql",
            "src/bench/App.vue",
            "src/bench/Makefile",
            "src/bench/notes.md",
            "tests/Foo.Tests/SecretTests.cs",
        ];
        foreach (var path in paths)
        {
            repository.WriteFile(path, $"// {path}\n");
            repository.Stage(path);
        }

        repository.Remove("src/bench/DeletedBench.cs");
        repository.Move("tests/RenamedSourceTests.cs", "src/RenamedTarget.cs");
        repository.CommitFile("src/bench/SecretBenchmark.cs", "// withheld benchmark\n", "add classification files");
    }
}
