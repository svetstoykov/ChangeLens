namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents the lightweight identity of one completed analysis run.
/// </summary>
/// <param name="RunId">The run identifier.</param>
/// <param name="Target">The comparison target reference accepted for the run. Cannot be <see langword="null" />.</param>
/// <param name="CompletedAtUnixMilliseconds">When the run reached its completed terminal state.</param>
public sealed record AnalysisRunReference(Guid RunId, string Target, long CompletedAtUnixMilliseconds);
