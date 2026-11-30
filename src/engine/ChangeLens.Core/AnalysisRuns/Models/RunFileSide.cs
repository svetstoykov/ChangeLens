namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Defines the side of a changed file that a file-access read returns.
/// </summary>
public enum RunFileSide
{
    /// <summary>The file as it was at the merge base.</summary>
    Before,

    /// <summary>The file as it was at the captured head.</summary>
    After,
}
