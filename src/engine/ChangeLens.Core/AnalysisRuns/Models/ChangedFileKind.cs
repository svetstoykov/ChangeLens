namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Defines the classification of a changed file derived from its repository-relative path.
/// </summary>
public enum ChangedFileKind
{
    /// <summary>A production or non-test, non-benchmark file.</summary>
    Code,

    /// <summary>A test file matched by the test path rules.</summary>
    Test,

    /// <summary>A benchmark file matched by the benchmark path rules.</summary>
    Benchmark,
}
