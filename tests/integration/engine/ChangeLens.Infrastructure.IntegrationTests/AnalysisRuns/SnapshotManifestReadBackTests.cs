using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies that the analysis run store reads a committed snapshot manifest back exactly as it was captured.
/// </summary>
public sealed class SnapshotManifestReadBackTests
{
    /// <summary>
    ///     Asynchronously fails with the stable unknown-run code when no run matches.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetSnapshotManifestAsyncUnknownRunFailsWithUnknownRun()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();

        var result = await fixture.Store.GetSnapshotManifestAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(result.Errors).Code);
    }

    /// <summary>
    ///     Asynchronously returns no manifest for a run that has not committed its capture.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetSnapshotManifestAsyncRunWithoutCaptureReturnsNull()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var runId = await fixture.CreateCapturingRunAsync();

        var result = await fixture.Store.GetSnapshotManifestAsync(runId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Data);
    }

    /// <summary>
    ///     Asynchronously returns the committed header and every entry, with each field preserved and entries ordered by path.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetSnapshotManifestAsyncReturnsCommittedManifestOrderedByPath()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var runId = await fixture.CreateCapturingRunAsync();
        var capture = fixture.Capture(runId, entryCount: 0, excludedTotal: 0);
        var absent = new string('0', 40);
        SnapshotManifestEntry[] entries =
        [
            new("z.txt", null, SnapshotChangeCategory.Added, "000000", "100644", absent, new string('1', 40)),
            new("b.txt", "a.txt", SnapshotChangeCategory.Renamed, "100644", "100644", new string('2', 40), new string('3', 40)),
            new("sub", null, SnapshotChangeCategory.Modified, "160000", "160000", new string('4', 40), new string('5', 40)),
            new("a.txt", null, SnapshotChangeCategory.Deleted, "100644", "000000", new string('6', 40), absent),
        ];
        capture = capture with { Manifest = capture.Manifest with { Entries = entries } };
        var committed = await fixture.Store.CommitCaptureAsync(runId, capture, 2_000, TestContext.Current.CancellationToken);
        Assert.True(committed.Data);

        var result = await fixture.Store.GetSnapshotManifestAsync(runId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var manifest = result.Data!;
        Assert.Equal(capture.Manifest.SnapshotId, manifest.SnapshotId);
        Assert.Equal(capture.Manifest.ManifestHash, manifest.ManifestHash);
        Assert.Equal(capture.Manifest.CanonicalRepositoryPathKey, manifest.CanonicalRepositoryPathKey);
        Assert.Equal(capture.Manifest.TargetReference, manifest.TargetReference);
        Assert.Equal(capture.Manifest.TargetRevision, manifest.TargetRevision);
        Assert.Equal(capture.Manifest.HeadRevision, manifest.HeadRevision);
        Assert.Equal(capture.Manifest.MergeBaseRevision, manifest.MergeBaseRevision);
        Assert.Equal(["a.txt", "b.txt", "sub", "z.txt"], manifest.Entries.Select(entry => entry.Path));
        Assert.Equal(entries.OrderBy(entry => entry.Path, StringComparer.Ordinal), manifest.Entries);
    }

    /// <summary>
    ///     Asynchronously preserves the analyzed source reference through a committed manifest read-back.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetSnapshotManifestAsyncReturnsCommittedSourceReference()
    {
        await using var fixture = await AnalysisRunStoreTestFixture.CreateAsync();
        var runId = await fixture.CreateCapturingRunAsync("refs/heads/feature");
        var capture = fixture.Capture(runId, entryCount: 1, excludedTotal: 0, sourceReference: "refs/heads/feature");
        var committed = await fixture.Store.CommitCaptureAsync(runId, capture, 2_000, TestContext.Current.CancellationToken);
        Assert.True(committed.Data);

        var result = await fixture.Store.GetSnapshotManifestAsync(runId, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("refs/heads/feature", result.Data!.SourceReference);
        Assert.Equal(capture.Manifest.HeadRevision, result.Data.HeadRevision);
    }
}
