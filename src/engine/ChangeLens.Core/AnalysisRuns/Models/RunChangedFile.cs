using ChangeLens.Core.Analysis.Snapshots.Models;

namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents one file changed by a run's frozen comparison.
/// </summary>
/// <param name="Path">The repository-relative path at the captured head. Cannot be <see langword="null" />.</param>
/// <param name="PreviousPath">The merge-base path of a renamed file; otherwise, <see langword="null" />.</param>
/// <param name="Category">The change category recorded in the manifest.</param>
/// <param name="Withheld">Whether the path rules withhold the file content.</param>
/// <param name="Kind">The path-derived classification of the file.</param>
public sealed record RunChangedFile(string Path, string? PreviousPath, SnapshotChangeCategory Category, bool Withheld, ChangedFileKind Kind);
