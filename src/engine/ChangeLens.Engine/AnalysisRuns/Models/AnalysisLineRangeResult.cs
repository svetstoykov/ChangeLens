namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the protocol projection of a contiguous range of file lines.
/// </summary>
/// <param name="StartLine">The first line of the range, counted from one.</param>
/// <param name="EndLine">The last line of the range, inclusive.</param>
internal sealed record AnalysisLineRangeResult(int StartLine, int EndLine);
