namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Defines what a file-access read could return for one side of one file.
/// </summary>
public enum RunFileState
{
    /// <summary>The side has readable text.</summary>
    Available,

    /// <summary>The file does not exist on that side, as for an added file's before side.</summary>
    Absent,

    /// <summary>The path rules withhold the file.</summary>
    Withheld,

    /// <summary>The blob contains a NUL byte or is not valid UTF-8.</summary>
    Binary,

    /// <summary>The blob, or the reply that would carry it, exceeds the file-access size bound.</summary>
    TooLarge,

    /// <summary>The blob is no longer in the repository, or the entry is a submodule.</summary>
    Unavailable,
}
