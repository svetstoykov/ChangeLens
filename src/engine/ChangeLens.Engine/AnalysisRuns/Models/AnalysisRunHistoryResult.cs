using System.Text.Json.Serialization;

namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents one terminal analysis run in a repository history list.
/// </summary>
/// <param name="RunId">The identifier assigned to the run.</param>
/// <param name="RequestedAt">The Unix timestamp in milliseconds when the run was requested.</param>
/// <param name="TerminalAt">The Unix timestamp in milliseconds when the run reached its terminal state.</param>
/// <param name="State">The terminal protocol state name.</param>
/// <param name="Target">The comparison target reference accepted for the run.</param>
/// <param name="Source">
///     The exact analyzed source reference, or <see langword="null" /> when the run analyzed the checked-out HEAD.
/// </param>
/// <param name="FailureCode">
///     The stored terminal failure code, or <see langword="null" /> when the run did not fail.
/// </param>
/// <param name="FindingCounts">
///     The published finding counts, or <see langword="null" /> when the run stored no reading model.
/// </param>
/// <param name="ExcludedUncommittedTotal">The recorded number of excluded uncommitted lineages.</param>
/// <param name="Freshness">Whether the run still matches the repository's current comparison facts.</param>
internal sealed record AnalysisRunHistoryResult(
    string RunId,
    long RequestedAt,
    long TerminalAt,
    string State,
    string Target,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Source,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? FailureCode,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AnalysisFindingCountsResult? FindingCounts,
    int ExcludedUncommittedTotal,
    string Freshness);
