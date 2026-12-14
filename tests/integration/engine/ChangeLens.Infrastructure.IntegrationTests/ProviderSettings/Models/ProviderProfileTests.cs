using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Models;

/// <summary>
///     Verifies that the provider profile string representation omits the API key.
/// </summary>
public sealed class ProviderProfileTests
{
    /// <summary>
    ///     Verifies a profile with a key prints the key as redacted and a local profile prints it as absent.
    /// </summary>
    [Fact]
    public void ToString_OmitsTheApiKey()
    {
        var hosted = ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenRouterProvider);
        var local = ProviderProfileFixtures.CreateLocalProfile();

        Assert.DoesNotContain(ProviderProfileFixtures.SentinelApiKey, hosted.ToString(), StringComparison.Ordinal);
        Assert.Contains("ApiKey = redacted", hosted.ToString(), StringComparison.Ordinal);
        Assert.Contains("ApiKey = absent", local.ToString(), StringComparison.Ordinal);
    }
}
