namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the published finding counts of one analysis run by protocol severity.
/// </summary>
/// <param name="Critical">The number of critical findings.</param>
/// <param name="Warning">The number of warning findings.</param>
/// <param name="Question">The number of informational findings presented as open questions.</param>
internal sealed record AnalysisFindingCountsResult(int Critical, int Warning, int Question);
