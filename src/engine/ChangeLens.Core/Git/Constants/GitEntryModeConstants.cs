namespace ChangeLens.Core.Git.Constants;

/// <summary>
///     Provides the Git tree entry modes the analysis stages recognize.
/// </summary>
internal static class GitEntryModeConstants
{
    /// <summary>The mode of a regular file.</summary>
    internal const string RegularFile = "100644";

    /// <summary>The mode of an executable file.</summary>
    internal const string ExecutableFile = "100755";

    /// <summary>The entry mode of a gitlink, the commit pointer Git records for a submodule.</summary>
    internal const string Gitlink = "160000";
}
