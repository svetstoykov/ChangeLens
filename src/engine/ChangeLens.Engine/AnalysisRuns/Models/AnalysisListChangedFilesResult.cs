namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the protocol result of listing the files changed by an analysis run.
/// </summary>
/// <param name="Files">The changed files in manifest order.</param>
internal sealed record AnalysisListChangedFilesResult(IReadOnlyList<AnalysisChangedFileResult> Files);
