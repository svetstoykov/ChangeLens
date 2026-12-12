namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>Represents the most recently completed run for the resolved canonical repository.</summary>
/// <param name="Run">The identity of the completed run.</param>
internal sealed record FoundAnalysisGetLastResult(AnalysisLastRunResult Run) : AnalysisGetLastResult;
