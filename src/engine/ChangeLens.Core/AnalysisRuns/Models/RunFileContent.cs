using ChangeLens.Core.Analysis.Snapshots.Models;

namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents one side of one file read from a run's frozen snapshot.
/// </summary>
/// <param name="Path">The repository-relative path at the captured head. Cannot be <see langword="null" />.</param>
/// <param name="PreviousPath">The merge-base path of a renamed file; otherwise, <see langword="null" />.</param>
/// <param name="Category">The manifest change category, or <see langword="null" /> for an unchanged file cited by the reading model.</param>
/// <param name="Side">The side that was read.</param>
/// <param name="State">What the read could return.</param>
/// <param name="Text">
///     The file lines joined with <c>\n</c> after secret redaction when <paramref name="State" /> is
///     <see cref="RunFileState.Available" />; otherwise, <see langword="null" />.
/// </param>
/// <param name="RedactedLineCount">The number of lines replaced by a redaction marker.</param>
/// <param name="ChangedLines">
///     The added or modified line ranges of an available after side; otherwise, <see langword="null" />.
/// </param>
/// <param name="ExceededAnalysisBlobLimit">
///     Whether the raw blob size exceeds the configured analysis bound, so analysis skipped the file.
/// </param>
public sealed record RunFileContent(
    string Path,
    string? PreviousPath,
    SnapshotChangeCategory? Category,
    RunFileSide Side,
    RunFileState State,
    string? Text,
    int RedactedLineCount,
    IReadOnlyList<RunLineRange>? ChangedLines,
    bool ExceededAnalysisBlobLimit);
