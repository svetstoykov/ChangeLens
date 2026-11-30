namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents a contiguous range of file lines.
/// </summary>
/// <param name="StartLine">The first line of the range, counted from one.</param>
/// <param name="EndLine">The last line of the range, inclusive.</param>
public sealed record RunLineRange(int StartLine, int EndLine);
