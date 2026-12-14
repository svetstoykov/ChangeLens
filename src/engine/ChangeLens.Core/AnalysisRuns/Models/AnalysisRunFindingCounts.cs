namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents the published finding counts of one analysis run grouped by severity.
/// </summary>
/// <param name="Critical">The number of critical findings.</param>
/// <param name="Warning">The number of warning findings.</param>
/// <param name="Question">The number of informational findings presented as open questions.</param>
public sealed record AnalysisRunFindingCounts(int Critical, int Warning, int Question);
