using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.Analysis.ReadingModel.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;

namespace ChangeLens.Engine.AnalysisRuns.Helpers;

/// <summary>
///     Maps transport-independent analysis run details to their engine protocol representation.
/// </summary>
internal static class AnalysisRunSummaryMapper
{
    /// <summary>Maps one Core detail to its protocol representation with no reading model.</summary>
    /// <param name="detail">The analysis run detail to map. Cannot be <see langword="null" />.</param>
    /// <returns>The protocol summary, or an error when a Core value has no approved protocol representation.</returns>
    internal static Result<Models.AnalysisRunSummaryResult> ToProtocol(AnalysisRunDetail detail) => ToProtocol(detail, null, null);

    /// <summary>Maps one Core detail and its stored reading projection to their protocol representation.</summary>
    /// <param name="detail">The analysis run detail to map. Cannot be <see langword="null" />.</param>
    /// <param name="readingModel">The stored reading model, or <see langword="null" /> when none is stored.</param>
    /// <param name="validationRemovals">
    ///     The stored validation removals, or <see langword="null" /> when no reading model is stored.
    /// </param>
    /// <returns>The protocol summary, or an error when a Core value has no approved protocol representation.</returns>
    internal static Result<Models.AnalysisRunSummaryResult> ToProtocol(
        AnalysisRunDetail detail,
        ReadingModelResult? readingModel,
        IReadOnlyList<ValidationRemovalResult>? validationRemovals)
    {
        var stateResult = ToStateString(detail.State);
        if (stateResult.IsFailure)
        {
            return Result.ErrorFromResult<Models.AnalysisRunSummaryResult>(stateResult);
        }

        var terminalResult = detail.Terminal is null
            ? Result.Success<Models.AnalysisTerminalResult?>(null)
            : ToTerminal(detail.Terminal);
        if (terminalResult.IsFailure)
        {
            return Result.ErrorFromResult<Models.AnalysisRunSummaryResult>(terminalResult);
        }

        return new Models.AnalysisRunSummaryResult(
            detail.RunId.ToString(),
            stateResult.Data!,
            new Models.AnalysisRepositoryResult(
                detail.Repository.RepositoryId.ToString(),
                detail.Repository.DisplayName,
                detail.Repository.CanonicalPath,
                detail.Repository.HeadRevision),
            new Models.AnalysisComparisonResult(
                detail.Comparison.Target,
                detail.Comparison.TargetRevision,
                detail.Comparison.FreshnessToken,
                detail.Comparison.Source),
            detail.RequestedAtUnixMilliseconds,
            detail.CaptureStartedAtUnixMilliseconds,
            detail.CapturedAtUnixMilliseconds,
            detail.SnapshotId?.ToString(),
            detail.CancellationRequested,
            !string.IsNullOrWhiteSpace(detail.ChangeContext),
            BuildFacts(detail),
            terminalResult.Data,
            detail.InterruptedAtUnixMilliseconds,
            detail.InterruptionReason,
            readingModel,
            validationRemovals);
    }

    private static IReadOnlyList<Models.AnalysisFactResult> BuildFacts(AnalysisRunDetail detail)
    {
        if (detail.CapturedAtUnixMilliseconds is null || detail.CapturedChangedFileCount is null)
        {
            return [];
        }

        var facts = new List<Models.AnalysisFactResult>(9)
        {
            new(AnalysisFactKind.ChangedFilesCaptured, detail.CapturedChangedFileCount.Value, null),
        };

        var counts = detail.ExcludedUncommittedCounts;
        if (counts is not null && counts.Total > 0)
        {
            facts.Add(new Models.AnalysisFactResult(AnalysisFactKind.ExcludedUncommittedFiles, counts.Total, DescribeExclusions(counts)));
        }

        if (detail.DetectedStackCount is { } stackCount)
        {
            facts.Add(new Models.AnalysisFactResult(
                AnalysisFactKind.RepositoryStackDetected, stackCount, LimitDetail(detail.DetectedStackDetail)));
        }

        if (detail.ChangedSymbolCount is { } symbolCount)
        {
            facts.Add(new Models.AnalysisFactResult(
                AnalysisFactKind.ChangedSymbolsExtracted, symbolCount, LimitDetail(detail.ChangedSymbolDetail)));
        }

        if (detail.CorrespondenceCandidateCount is { } candidateCount)
        {
            facts.Add(new Models.AnalysisFactResult(AnalysisFactKind.CorrespondenceCandidates, candidateCount, null));
        }

        if (detail.RelatedTestCount is { } relatedTestCount)
        {
            facts.Add(new Models.AnalysisFactResult(
                AnalysisFactKind.RelatedTestsLinked, relatedTestCount, LimitDetail(detail.RelatedTestDetail)));
        }

        if (detail.DisclosedEvidenceNodeCount is { } disclosedCount)
        {
            facts.Add(new Models.AnalysisFactResult(AnalysisFactKind.DisclosedEvidenceNodes, disclosedCount, null));
        }

        if (detail.ValidationRemovalCount is { } removalCount)
        {
            facts.Add(new Models.AnalysisFactResult(AnalysisFactKind.ValidationRemovals, removalCount, null));
        }

        return facts;
    }

    private static string? LimitDetail(string? detail) =>
        detail is { Length: > AnalysisFactKind.MaximumDetailLength }
            ? detail[..AnalysisFactKind.MaximumDetailLength]
            : detail;

    private static string DescribeExclusions(ExcludedUncommittedCounts counts)
    {
        var clauses = new List<string>(4);
        if (counts.Staged > 0)
        {
            clauses.Add($"{counts.Staged} staged");
        }

        if (counts.Unstaged > 0)
        {
            clauses.Add($"{counts.Unstaged} unstaged");
        }

        if (counts.Untracked > 0)
        {
            clauses.Add($"{counts.Untracked} untracked");
        }

        if (counts.Conflicted > 0)
        {
            clauses.Add($"{counts.Conflicted} conflicted");
        }

        return string.Join(", ", clauses);
    }

    /// <summary>Maps one durable run state to its protocol state name.</summary>
    /// <param name="state">The durable lifecycle state.</param>
    /// <returns>The protocol state name, or an internal error when the state has no approved name.</returns>
    internal static Result<string> ToStateString(AnalysisRunState state) => state switch
    {
        AnalysisRunState.PendingCapture => "pendingCapture",
        AnalysisRunState.Capturing => "capturing",
        AnalysisRunState.UnderstandingRepository => "understandingRepository",
        AnalysisRunState.CollectingEvidence => "collectingEvidence",
        AnalysisRunState.ConnectingEvidence => "connectingEvidence",
        AnalysisRunState.AssemblingStory => "assemblingStory",
        AnalysisRunState.ValidatingAndPublishing => "validatingAndPublishing",
        AnalysisRunState.Completed => "completed",
        AnalysisRunState.CompletedWithLimitations => "completedWithLimitations",
        AnalysisRunState.Cancelled => "cancelled",
        AnalysisRunState.Failed => "failed",
        AnalysisRunState.Interrupted => "interrupted",
        _ => OperationError.InternalError("The analysis run state is not approved for the engine protocol.",
            AnalysisProtocolErrorCode.UnmappedRunState),
    };

    private static Result<Models.AnalysisTerminalResult?> ToTerminal(AnalysisTerminalSummary terminal) => terminal.Kind switch
    {
        AnalysisTerminalKind.Completed => new Models.CompletedAnalysisTerminalResult(terminal.TerminalAtUnixMilliseconds),
        AnalysisTerminalKind.CompletedWithLimitations => new Models.CompletedWithLimitationsAnalysisTerminalResult(
            terminal.TerminalAtUnixMilliseconds,
            terminal.LimitationCount!.Value),
        AnalysisTerminalKind.Cancelled => new Models.CancelledAnalysisTerminalResult(terminal.TerminalAtUnixMilliseconds),
        AnalysisTerminalKind.Failed => new Models.FailedAnalysisTerminalResult(terminal.TerminalAtUnixMilliseconds, terminal.FailureCode!),
        _ => OperationError.InternalError("The terminal kind is not approved for the engine protocol.",
            AnalysisProtocolErrorCode.UnmappedTerminalKind),
    };
}
