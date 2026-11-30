namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the protocol result of reading one side of one file from an analysis run.
/// </summary>
/// <param name="Path">The repository-relative path at the captured head.</param>
/// <param name="PreviousPath">The merge-base path of a renamed file, or <see langword="null" />.</param>
/// <param name="Status">The change category wire value, or <c>unchanged</c> for a cited unchanged file.</param>
/// <param name="Side">The side wire value.</param>
/// <param name="State">The file state wire value.</param>
/// <param name="Text">The redacted file text when the state is <c>available</c>; otherwise, <see langword="null" />.</param>
/// <param name="RedactedLineCount">The number of lines replaced by a redaction marker.</param>
/// <param name="ChangedLines">The added or modified line ranges of an available after side; otherwise, <see langword="null" />.</param>
/// <param name="ExceededAnalysisBlobLimit">Whether the raw blob size exceeds the configured analysis bound.</param>
internal sealed record AnalysisFileContentResult(
    string Path,
    string? PreviousPath,
    string Status,
    string Side,
    string State,
    string? Text,
    int RedactedLineCount,
    IReadOnlyList<AnalysisLineRangeResult>? ChangedLines,
    bool ExceededAnalysisBlobLimit);
