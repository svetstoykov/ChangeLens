namespace ChangeLens.Core.Analysis.RelatedTests.Constants;

/// <summary>
///     Provides the fixed bounds and stop names used by static related-test discovery.
/// </summary>
public static class RelatedTestConstants
{
    /// <summary>Defines the file name suffix for Pester scripts.</summary>
    public const string PesterTestSuffix = ".Tests.ps1";

    /// <summary>Defines the maximum number of candidate test files read per run.</summary>
    public const int MaximumCandidateFiles = 250;

    /// <summary>Defines the maximum number of related test files published per run.</summary>
    public const int MaximumPublishedFiles = 40;

    /// <summary>Defines the maximum number of test cases published per file.</summary>
    public const int MaximumCasesPerFile = 30;

    /// <summary>Defines the smallest matched name length that may create a symbol-reference link.</summary>
    public const int MinimumSymbolNameLength = 4;

    /// <summary>Defines the high-frequency names that need a container or import qualification to link.</summary>
    public static IReadOnlySet<string> StopNames { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "ToString", "Equals", "Dispose", "Main", "Init", "Setup", "Run", "Get", "Set",
    };
}
