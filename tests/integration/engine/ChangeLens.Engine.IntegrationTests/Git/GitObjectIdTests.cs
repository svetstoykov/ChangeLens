using ChangeLens.Core.Git.Helpers;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Git;

/// <summary>
///     Verifies that <see cref="GitObjectId" /> accepts only full lowercase SHA-1 and SHA-256 identifiers.
/// </summary>
public sealed class GitObjectIdTests
{
    /// <summary>
    ///     Accepts a 40- or 64-character lowercase hexadecimal identifier.
    /// </summary>
    [Theory]
    [InlineData(40)]
    [InlineData(64)]
    public void IsSupportedLowercaseHexOfSupportedLengthReturnsTrue(int length)
    {
        Assert.True(GitObjectId.IsSupported(new string('a', length - 1) + "0"));
    }

    /// <summary>
    ///     Rejects uppercase hexadecimal, unsupported lengths, and non-hexadecimal characters.
    /// </summary>
    [Theory]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaA")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaA")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("gggggggggggggggggggggggggggggggggggggggg")]
    [InlineData("")]
    public void IsSupportedUppercaseWrongLengthOrNonHexReturnsFalse(string value)
    {
        Assert.False(GitObjectId.IsSupported(value));
    }
}
