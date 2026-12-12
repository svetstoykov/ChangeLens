using ChangeLens.Core.Analysis.Snapshots.Helpers;
using ChangeLens.Core.Analysis.Snapshots.Models;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Git;

/// <summary>
///     Verifies the single diagnostic wording for skipped frozen Git blobs.
/// </summary>
public sealed class FrozenGitBlobSkipDescriptionsTests
{
    /// <summary>
    ///     Describes each skip reason with one stable phrase.
    /// </summary>
    [Theory]
    [InlineData(FrozenGitBlobSkipReason.Binary, "binary content")]
    [InlineData(FrozenGitBlobSkipReason.TooLarge, "Skipped because the file exceeds the analysis size limit")]
    [InlineData(FrozenGitBlobSkipReason.None, "unreadable content")]
    public void DescribeReturnsStablePhrase(FrozenGitBlobSkipReason reason, string expected)
    {
        Assert.Equal(expected, FrozenGitBlobSkipDescriptions.Describe(reason));
    }
}
