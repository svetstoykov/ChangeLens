using ChangeLens.Core.Analysis.Snapshots.Models;

namespace ChangeLens.Core.Analysis.Snapshots.Helpers;

/// <summary>
///     Provides the short diagnostic text for a skipped frozen Git blob.
/// </summary>
internal static class FrozenGitBlobSkipDescriptions
{
    /// <summary>
    ///     Describes why a frozen Git blob was not returned as text.
    /// </summary>
    /// <param name="reason">The frozen-read skip reason.</param>
    /// <returns>The short skip reason recorded in analysis diagnostics.</returns>
    internal static string Describe(FrozenGitBlobSkipReason reason) => reason switch
    {
        FrozenGitBlobSkipReason.Binary => "binary content",
        FrozenGitBlobSkipReason.TooLarge => "Skipped because the file exceeds the analysis size limit",
        _ => "unreadable content",
    };
}
