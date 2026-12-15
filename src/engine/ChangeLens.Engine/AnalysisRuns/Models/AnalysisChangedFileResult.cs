namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the protocol projection of one file changed by an analysis run.
/// </summary>
/// <param name="Path">The repository-relative path at the captured head.</param>
/// <param name="PreviousPath">The merge-base path of a renamed file, or <see langword="null" />.</param>
/// <param name="Status">The change category wire value.</param>
/// <param name="Withheld">Whether the file content is withheld by the path rules.</param>
/// <param name="Kind">The changed file kind wire value.</param>
internal sealed record AnalysisChangedFileResult(string Path, string? PreviousPath, string Status, bool Withheld, string Kind);
