namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents one durable terminal analysis run as read from storage before freshness is resolved.
/// </summary>
/// <param name="RunId">The run identifier.</param>
/// <param name="RequestedAtUnixMilliseconds">When the run was accepted.</param>
/// <param name="TerminalAtUnixMilliseconds">When the run reached its terminal state.</param>
/// <param name="State">The terminal lifecycle state.</param>
/// <param name="Target">The accepted comparison target reference.</param>
/// <param name="Source">The analyzed source reference, or <see langword="null" /> for a checked-out HEAD run.</param>
/// <param name="FailureCode">The stored terminal failure code, or <see langword="null" /> when the run did not fail.</param>
/// <param name="FindingCounts">
///     The published finding counts, or <see langword="null" /> when the run stored no reading model.
/// </param>
/// <param name="ExcludedUncommittedTotal">The recorded number of excluded uncommitted lineages.</param>
/// <param name="FreshnessToken">The freshness token accepted for the run.</param>
public sealed record AnalysisRunHistoryRecord(
    Guid RunId,
    long RequestedAtUnixMilliseconds,
    long TerminalAtUnixMilliseconds,
    AnalysisRunState State,
    string Target,
    string? Source,
    string? FailureCode,
    AnalysisRunFindingCounts? FindingCounts,
    int ExcludedUncommittedTotal,
    string FreshnessToken);
