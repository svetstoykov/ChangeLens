using ChangeLens.Core.AnalysisRuns.Models;

namespace ChangeLens.Infrastructure.AnalysisRuns.Persistence.Entities;

/// <summary>
///     Represents persisted durable state for one analysis run.
/// </summary>
internal sealed class AnalysisRunEntity
{
    /// <summary>
    ///     Gets or sets the run identifier.
    /// </summary>
    public Guid RunId { get; set; }

    /// <summary>
    ///     Gets or sets the ChangeLens-generated repository identifier.
    /// </summary>
    public Guid RepositoryId { get; set; }

    /// <summary>
    ///     Gets or sets the repository display name captured at acceptance.
    /// </summary>
    public required string RepositoryDisplayName { get; set; }

    /// <summary>
    ///     Gets or sets the canonical absolute repository path captured at acceptance.
    /// </summary>
    public required string CanonicalRepositoryPath { get; set; }

    /// <summary>
    ///     Gets or sets the normalized key derived from the canonical repository path.
    /// </summary>
    public required string CanonicalRepositoryPathKey { get; set; }

    /// <summary>
    ///     Gets or sets the analyzed revision captured at acceptance, which is the checked-out HEAD or the source revision.
    /// </summary>
    public required string HeadRevision { get; set; }

    /// <summary>
    ///     Gets or sets the optional analyzed source reference, or <see langword="null" /> when the run analyzed the
    ///     checked-out HEAD.
    /// </summary>
    public string? SourceRef { get; set; }

    /// <summary>
    ///     Gets or sets the accepted comparison target reference.
    /// </summary>
    public required string Target { get; set; }

    /// <summary>
    ///     Gets or sets the resolved comparison target revision captured at acceptance.
    /// </summary>
    public required string TargetRevision { get; set; }

    /// <summary>
    ///     Gets or sets the freshness token used to detect a stale acceptance.
    /// </summary>
    public required string FreshnessToken { get; set; }

    /// <summary>
    ///     Gets or sets the optional free-text change context supplied at acceptance, or <see langword="null" />
    ///     when none was supplied.
    /// </summary>
    public string? ChangeContext { get; set; }

    /// <summary>
    ///     Gets or sets the durable lifecycle state.
    /// </summary>
    public AnalysisRunState State { get; set; }

    /// <summary>
    ///     Gets or sets the acceptance timestamp in UTC Unix milliseconds.
    /// </summary>
    public long RequestedAtUnixMilliseconds { get; set; }

    /// <summary>
    ///     Gets or sets the take timestamp in UTC Unix milliseconds, or <see langword="null" /> before the run is
    ///     taken.
    /// </summary>
    public long? CaptureStartedAtUnixMilliseconds { get; set; }

    /// <summary>
    ///     Gets or sets the capture-completion timestamp in UTC Unix milliseconds, or <see langword="null" />
    ///     before capture completes.
    /// </summary>
    public long? CapturedAtUnixMilliseconds { get; set; }

    /// <summary>
    ///     Gets or sets the timestamp in UTC Unix milliseconds at which the run entered its first analysis stage,
    ///     or <see langword="null" /> before that transition.
    /// </summary>
    public long? AnalysisStartedAtUnixMilliseconds { get; set; }

    /// <summary>
    ///     Gets or sets the terminal timestamp in UTC Unix milliseconds, or <see langword="null" /> while the run
    ///     is not yet terminal.
    /// </summary>
    public long? TerminalAtUnixMilliseconds { get; set; }

    /// <summary>
    ///     Gets or sets the timestamp in UTC Unix milliseconds at which the run was classified interrupted, or
    ///     <see langword="null" /> when the run was never interrupted.
    /// </summary>
    public long? InterruptedAtUnixMilliseconds { get; set; }

    /// <summary>
    ///     Gets or sets the timestamp in UTC Unix milliseconds at which cancellation was durably requested, or
    ///     <see langword="null" /> when cancellation was never requested.
    /// </summary>
    public long? CancellationRequestedAtUnixMilliseconds { get; set; }

    /// <summary>
    ///     Gets or sets the identifier of the captured evidence snapshot, or <see langword="null" /> before
    ///     capture completes.
    /// </summary>
    public Guid? SnapshotId { get; set; }

    /// <summary>
    ///     Gets or sets the deterministic content hash of the captured manifest, or <see langword="null" /> before
    ///     capture completes.
    /// </summary>
    public string? ManifestHash { get; set; }

    /// <summary>
    ///     Gets or sets the resolved comparison target revision captured at the capture cut, or
    ///     <see langword="null" /> before capture completes.
    /// </summary>
    public string? TargetRevisionAtCapture { get; set; }

    /// <summary>
    ///     Gets or sets the resolved HEAD revision captured at the capture cut, or <see langword="null" /> before
    ///     capture completes.
    /// </summary>
    public string? HeadRevisionAtCapture { get; set; }

    /// <summary>
    ///     Gets or sets the unique merge-base revision captured at the capture cut, or <see langword="null" />
    ///     before capture completes.
    /// </summary>
    public string? MergeBaseRevision { get; set; }

    /// <summary>
    ///     Gets or sets the number of manifest entries captured, or <see langword="null" /> before capture
    ///     completes.
    /// </summary>
    public int? CapturedChangedFileCount { get; set; }

    /// <summary>
    ///     Gets or sets the total number of distinct excluded uncommitted lineages, or <see langword="null" />
    ///     before capture completes.
    /// </summary>
    public int? ExcludedUncommittedTotal { get; set; }

    /// <summary>
    ///     Gets or sets the number of distinct excluded lineages with staged changes, or <see langword="null" />
    ///     before capture completes.
    /// </summary>
    public int? ExcludedStagedCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of distinct excluded lineages with unstaged changes, or <see langword="null" />
    ///     before capture completes.
    /// </summary>
    public int? ExcludedUnstagedCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of distinct excluded untracked lineages, or <see langword="null" /> before
    ///     capture completes.
    /// </summary>
    public int? ExcludedUntrackedCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of distinct excluded unmerged lineages, or <see langword="null" /> before
    ///     capture completes.
    /// </summary>
    public int? ExcludedConflictedCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of unchanged files correspondence ranking returned, or <see langword="null" />
    ///     before ranking finishes.
    /// </summary>
    public int? CorrespondenceCandidateCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of evidence nodes context policy disclosed, or <see langword="null" /> before
    ///     context policy finishes.
    /// </summary>
    public int? DisclosedEvidenceNodeCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of ecosystem profiles the repository profile detected, or <see langword="null" />
    ///     before profiling finishes.
    /// </summary>
    public int? DetectedStackCount { get; set; }

    /// <summary>
    ///     Gets or sets the concise detected-stack summary, or <see langword="null" /> before profiling finishes.
    /// </summary>
    public string? DetectedStackDetail { get; set; }

    /// <summary>
    ///     Gets or sets the number of changed declarations symbol extraction parsed, or <see langword="null" /> before
    ///     extraction finishes.
    /// </summary>
    public int? ChangedSymbolCount { get; set; }

    /// <summary>
    ///     Gets or sets the concise changed-file and language summary, or <see langword="null" /> before extraction
    ///     finishes.
    /// </summary>
    public string? ChangedSymbolDetail { get; set; }

    /// <summary>
    ///     Gets or sets the number of statically linked test cases, or <see langword="null" /> before related-test
    ///     discovery finishes.
    /// </summary>
    public int? RelatedTestCount { get; set; }

    /// <summary>
    ///     Gets or sets the concise related-test summary, or <see langword="null" /> before related-test discovery
    ///     finishes.
    /// </summary>
    public string? RelatedTestDetail { get; set; }

    /// <summary>
    ///     Gets or sets the number of draft items mechanical validation removed, or <see langword="null" /> before
    ///     validation finishes.
    /// </summary>
    public int? ValidationRemovalCount { get; set; }

    /// <summary>
    ///     Gets or sets the protocol JSON of the published reading model, or <see langword="null" /> unless the run
    ///     completed with a stored projection.
    /// </summary>
    public string? ReadingModelJson { get; set; }

    /// <summary>
    ///     Gets or sets the protocol JSON array of validation removals, or <see langword="null" /> unless the run
    ///     completed with a stored projection.
    /// </summary>
    public string? ValidationRemovalsJson { get; set; }

    /// <summary>
    ///     Gets or sets the recorded limitation count for a terminal run, or <see langword="null" /> while the run
    ///     is not yet terminal.
    /// </summary>
    public int? TerminalLimitationCount { get; set; }

    /// <summary>
    ///     Gets or sets the stable terminal failure code for a failed run, or <see langword="null" /> when the run
    ///     did not fail.
    /// </summary>
    public string? TerminalFailureCode { get; set; }

    /// <summary>
    ///     Gets or sets the stable interruption reason, or <see langword="null" /> when the run was never
    ///     interrupted.
    /// </summary>
    public string? InterruptionReason { get; set; }

    /// <summary>
    ///     Gets or sets the planned steps belonging to this run.
    /// </summary>
    public List<AnalysisRunStepEntity> Steps { get; set; } = [];
}
