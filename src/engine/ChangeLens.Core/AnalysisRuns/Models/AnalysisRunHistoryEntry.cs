namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents one terminal analysis run with its resolved freshness against the repository.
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
/// <param name="Freshness">Whether the run still matches the repository's current comparison facts.</param>
public sealed record AnalysisRunHistoryEntry(
    Guid RunId,
    long RequestedAtUnixMilliseconds,
    long TerminalAtUnixMilliseconds,
    AnalysisRunState State,
    string Target,
    string? Source,
    string? FailureCode,
    AnalysisRunFindingCounts? FindingCounts,
    int ExcludedUncommittedTotal,
    AnalysisRunFreshness Freshness);
