namespace ChangeLens.Core.Git.Constants;

/// <summary>
///     Provides the Git tree entry modes the analysis stages recognize.
/// </summary>
internal static class GitEntryModeConstants
{
    /// <summary>The entry mode of a gitlink, the commit pointer Git records for a submodule.</summary>
    internal const string Gitlink = "160000";
}
