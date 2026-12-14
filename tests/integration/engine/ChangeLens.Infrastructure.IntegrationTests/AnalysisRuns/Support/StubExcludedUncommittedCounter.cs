using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;

/// <summary>
///     Provides a caller-selected finish-time excluded-lineage recount for store integration tests.
/// </summary>
/// <remarks>
///     The default outcome reports that the working tree could not be read, so the store keeps its capture-time counts.
/// </remarks>
internal sealed class StubExcludedUncommittedCounter(Result<ExcludedUncommittedCounts>? result = null)
    : IExcludedUncommittedCounter
{
    /// <summary>
    ///     Gets the canonical path supplied by the most recent call.
    /// </summary>
    internal string? LastCanonicalPath { get; private set; }

    /// <summary>
    ///     Gets the committed entries supplied by the most recent call.
    /// </summary>
    internal IReadOnlyList<SnapshotManifestEntry> LastCommittedEntries { get; private set; } = [];

    /// <summary>
    ///     Gets the number of recount calls observed.
    /// </summary>
    internal int CallCount { get; private set; }

    /// <inheritdoc />
    public Task<Result<ExcludedUncommittedCounts>> CountAsync(
        string canonicalPath,
        IReadOnlyList<SnapshotManifestEntry> committedEntries,
        CancellationToken cancellationToken)
    {
        this.CallCount++;
        this.LastCanonicalPath = canonicalPath;
        this.LastCommittedEntries = committedEntries;
        return Task.FromResult(result
            ?? Result.ErrorFromResult<ExcludedUncommittedCounts>(Result.Fail(
                OperationError.ExternalDependencyFailure("The uncommitted recount could not read the working tree.",
                    "analysis.captureFailed"))));
    }
}
