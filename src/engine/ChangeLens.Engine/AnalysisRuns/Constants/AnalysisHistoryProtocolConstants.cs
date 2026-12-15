namespace ChangeLens.Engine.AnalysisRuns.Constants;

/// <summary>
///     Provides fixed protocol literals for analysis history actions.
/// </summary>
internal static class AnalysisHistoryProtocolConstants
{
    /// <summary>The <c>deleted</c> deletion result state.</summary>
    internal const string DeletedState = "deleted";

    /// <summary>The <c>current</c> run freshness.</summary>
    internal const string FreshnessCurrent = "current";

    /// <summary>The <c>stale</c> run freshness.</summary>
    internal const string FreshnessStale = "stale";

    /// <summary>The <c>unknown</c> run freshness.</summary>
    internal const string FreshnessUnknown = "unknown";
}
