namespace ChangeLens.Engine.AnalysisRuns.Constants;

/// <summary>
///     Provides fixed action names for analysis protocol requests.
/// </summary>
internal static class AnalysisActionConstants
{
    /// <summary>Defines the action that starts an analysis run.</summary>
    internal const string StartAction = "analysis.start";

    /// <summary>Defines the action that looks up the active run for a repository.</summary>
    internal const string GetActiveAction = "analysis.getActive";

    /// <summary>Defines the action that looks up the most recently completed run for a repository.</summary>
    internal const string GetLastAction = "analysis.getLast";

    /// <summary>Defines the action that polls one analysis run.</summary>
    internal const string PollRunAction = "analysis.pollRun";

    /// <summary>Defines the action that requests cancellation of one analysis run.</summary>
    internal const string CancelAction = "analysis.cancel";

    /// <summary>Defines the action that lists the files changed by a completed analysis run.</summary>
    internal const string ListChangedFilesAction = "analysis.listChangedFiles";

    /// <summary>Defines the action that reads one side of one file from a completed analysis run.</summary>
    internal const string GetFileContentAction = "analysis.getFileContent";

    /// <summary>Defines the action that lists the terminal runs of a repository.</summary>
    internal const string ListRunsAction = "analysis.listRuns";

    /// <summary>Defines the action that deletes one terminal analysis run.</summary>
    internal const string DeleteRunAction = "analysis.deleteRun";
}
