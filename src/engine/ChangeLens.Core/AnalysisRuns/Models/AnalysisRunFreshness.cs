namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Defines whether a finished run still matches the repository's current comparison facts.
/// </summary>
public enum AnalysisRunFreshness
{
    /// <summary>The run's stored freshness token still matches the repository.</summary>
    Current,

    /// <summary>The run's stored freshness token no longer matches the repository.</summary>
    Stale,

    /// <summary>The repository's current freshness token could not be computed.</summary>
    Unknown,
}
