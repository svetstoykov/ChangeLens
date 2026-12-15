namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the protocol result of deleting one analysis run.
/// </summary>
/// <param name="State">The fixed deletion result state.</param>
internal sealed record AnalysisDeleteRunResult(string State);
