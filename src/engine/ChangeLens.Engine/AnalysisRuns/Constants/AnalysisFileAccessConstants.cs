namespace ChangeLens.Engine.AnalysisRuns.Constants;

/// <summary>
///     Provides stable wire values for the analysis file-access actions.
/// </summary>
internal static class AnalysisFileAccessConstants
{
    /// <summary>The status of an unchanged file cited by the reading model.</summary>
    internal const string UnchangedStatus = "unchanged";

    /// <summary>The <c>available</c> file state.</summary>
    internal const string AvailableState = "available";

    /// <summary>The <c>absent</c> file state.</summary>
    internal const string AbsentState = "absent";

    /// <summary>The <c>withheld</c> file state.</summary>
    internal const string WithheldState = "withheld";

    /// <summary>The <c>binary</c> file state.</summary>
    internal const string BinaryState = "binary";

    /// <summary>The <c>tooLarge</c> file state.</summary>
    internal const string TooLargeState = "tooLarge";

    /// <summary>The <c>unavailable</c> file state.</summary>
    internal const string UnavailableState = "unavailable";

    /// <summary>The <c>code</c> changed file kind.</summary>
    internal const string CodeKind = "code";

    /// <summary>The <c>test</c> changed file kind.</summary>
    internal const string TestKind = "test";

    /// <summary>The <c>benchmark</c> changed file kind.</summary>
    internal const string BenchmarkKind = "benchmark";
}
