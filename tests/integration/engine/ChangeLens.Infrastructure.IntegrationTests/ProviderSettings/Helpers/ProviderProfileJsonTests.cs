using System.Text;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Helpers;

/// <summary>
///     Verifies the strict version 1 provider profile JSON contract.
/// </summary>
public sealed class ProviderProfileJsonTests
{
    /// <summary>
    ///     Verifies a valid hosted and a valid local document read into the expected immutable profiles.
    /// </summary>
    [Fact]
    public void Read_ReturnsValidHostedAndLocalProfiles()
    {
        var hosted = ReadJson(ProviderProfileFixtures.ValidHostedDocument);
        var local = ReadJson(ProviderProfileFixtures.ValidLocalDocument);

        Assert.True(hosted.IsSuccess);
        Assert.Equal(ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider), hosted.Data);
        Assert.True(local.IsSuccess);
        Assert.Equal(ProviderProfileFixtures.CreateLocalProfile(), local.Data);
    }

    /// <summary>
    ///     Verifies malformed, unknown, duplicate, oversized, and invalid documents read as unreadable.
    /// </summary>
    [Fact]
    public void Read_RejectsUntrustedDocuments()
    {
        foreach (var document in ProviderProfileFixtures.UnreadableDocuments)
        {
            AssertUnreadable(ReadJson(document));
        }

        var oversized = ProviderProfileFixtures.ValidHostedDocument + new string(' ', ProviderSettingsConstants.MaximumProfileBytes);
        AssertUnreadable(ReadJson(oversized));
    }

    /// <summary>
    ///     Verifies a document without any content reads as unreadable.
    /// </summary>
    [Fact]
    public void Read_RejectsEmptyContent()
    {
        var result = ProviderProfileJson.Read(ReadOnlyMemory<byte>.Empty);

        AssertUnreadable(result);
    }

    private static Result<ProviderProfile> ReadJson(string document) =>
        ProviderProfileJson.Read(Encoding.UTF8.GetBytes(document));

    private static void AssertUnreadable(Result<ProviderProfile> result)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorType.UnprocessableInput, error.Type);
        Assert.Equal(ProviderSettingsErrorCode.Unreadable, error.Code);
        Assert.DoesNotContain(ProviderProfileFixtures.SentinelApiKey, error.Message, StringComparison.Ordinal);
    }
}
