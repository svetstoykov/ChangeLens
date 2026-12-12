namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the lightweight protocol identity of the most recently completed analysis run.
/// </summary>
/// <param name="RunId">The identifier assigned to the run.</param>
/// <param name="Target">The comparison target reference accepted for the run.</param>
/// <param name="CompletedAt">The Unix timestamp in milliseconds when the run completed.</param>
internal sealed record AnalysisLastRunResult(string RunId, string Target, long CompletedAt);
