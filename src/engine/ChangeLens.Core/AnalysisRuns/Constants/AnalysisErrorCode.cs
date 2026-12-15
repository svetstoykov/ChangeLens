namespace ChangeLens.Core.AnalysisRuns.Constants;

/// <summary>
///     Provides stable Core-originated analysis error codes.
/// </summary>
public static class AnalysisErrorCode
{
    /// <summary>Identifies a repository path that cannot be resolved to an available repository.</summary>
    public const string RepositoryUnavailable = "analysis.repositoryUnavailable";

    /// <summary>Identifies a run identifier with no matching durable run.</summary>
    public const string UnknownRun = "analysis.unknownRun";

    /// <summary>Identifies a run whose file content or changed-file list was requested before the run completed.</summary>
    public const string RunNotCompleted = "analysis.runNotCompleted";

    /// <summary>Identifies a run that cannot be deleted because it is still active.</summary>
    public const string RunNotFinished = "analysis.runNotFinished";

    /// <summary>Identifies a file path that is neither changed by the run nor cited by its reading model.</summary>
    public const string FileNotInRun = "analysis.fileNotInRun";
}
