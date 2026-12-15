namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the protocol result of listing a repository's terminal analysis runs.
/// </summary>
/// <param name="Runs">The terminal runs in descending request order.</param>
internal sealed record AnalysisListRunsResult(IReadOnlyList<AnalysisRunHistoryResult> Runs);
