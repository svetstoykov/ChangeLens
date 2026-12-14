using System.Text.Json;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings;

/// <summary>
///     Verifies the real Engine process selects desktop provider settings only from the raw launch argument.
/// </summary>
public sealed class ProviderSettingsDesktopProtocolTests
{
    private const string FreshnessToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string Revision = "rev-deepseek-0123456789";
    private const string SentinelKey = "sk-test-SENTINEL-0007";

    /// <summary>Verifies desktop mode ignores configured completion settings and refuses a start without a profile.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopModeWithoutAProfileReturnsAbsentAndRefusesStart()
    {
        using var keyDirectory = new TemporaryDirectory();
        var keyPath = Path.Combine(keyDirectory.DirectoryPath, "secrets.env");
        await File.WriteAllTextAsync(keyPath, $"CHANGELENS_API_KEY={SentinelKey}", TestContext.Current.CancellationToken);
        await using var engine = ProtocolTestEngine.Start(
            environment: new Dictionary<string, string?>
            {
                ["ChangeLens__Analysis__ModelCompletion__BaseUrl"] = "https://example.invalid/v1",
                ["ChangeLens__Analysis__ModelCompletion__Model"] = "configured-model",
                ["ChangeLens__Analysis__ModelCompletion__ApiKeyFile"] = keyPath,
            },
            engineArguments: ["--desktop"]);

        using var get = await engine.SendAsync("providerSettings.get", "desktop-get", "{}");
        using var start = await engine.SendAsync(
            "analysis.start",
            "desktop-start",
            JsonSerializer.Serialize(new
            {
                path = "/not-a-repository",
                target = "refs/heads/main",
                freshnessToken = FreshnessToken,
                providerRevision = Revision,
            }));

        Assert.Equal("absent", get.RootElement.GetProperty("result").GetProperty("state").GetString());
        Assert.Equal(
            ProviderSettingsErrorCode.NotConfigured,
            Assert.Single(start.RootElement.GetProperty("errors").EnumerateArray()).GetProperty("code").GetString());
        Assert.DoesNotContain(SentinelKey, get.RootElement.GetRawText(), StringComparison.Ordinal);
    }

    /// <summary>Verifies the standalone host still analyzes without a profile and ignores the optional revision.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task StandaloneModeDoesNotRequireAProfile()
    {
        await using var engine = ProtocolTestEngine.Start();

        using var start = await engine.SendAsync(
            "analysis.start",
            "standalone-start",
            JsonSerializer.Serialize(new
            {
                path = "/not-a-repository",
                target = "refs/heads/main",
                freshnessToken = FreshnessToken,
            }));

        var error = Assert.Single(start.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("repository.pathNotFound", error.GetProperty("code").GetString());
    }

    /// <summary>Verifies configuration cannot select desktop mode without the raw argument.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ConfigurationCannotSelectDesktopMode()
    {
        await using var engine = ProtocolTestEngine.Start(
            environment: new Dictionary<string, string?>
            {
                ["ChangeLens__Desktop"] = "true",
                ["ChangeLens__Hosting__LaunchMode"] = "desktop",
            });

        using var start = await engine.SendAsync(
            "analysis.start",
            "configured-start",
            JsonSerializer.Serialize(new
            {
                path = "/not-a-repository",
                target = "refs/heads/main",
                freshnessToken = FreshnessToken,
            }));

        var error = Assert.Single(start.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("repository.pathNotFound", error.GetProperty("code").GetString());
    }

    /// <summary>Verifies desktop get reports a configured profile without its key and start checks the revision.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopModeReportsConfiguredProfileAndChecksTheStartRevision()
    {
        await using var engine = ProtocolTestEngine.Start(engineArguments: ["--desktop"]);
        await WriteProfileAsync(engine, new ProviderProfile(
            ProviderSettingsConstants.CurrentVersion,
            Revision,
            ProviderSettingsConstants.DeepSeekProvider,
            ProviderSettingsConstants.ApiKeyConnection,
            "deepseek-chat",
            128_000,
            8_192,
            100_000,
            ApiKey: SentinelKey));

        using var get = await engine.SendAsync("providerSettings.get", "desktop-get", "{}");
        using var matching = await engine.SendAsync(
            "analysis.start",
            "desktop-matching",
            JsonSerializer.Serialize(new
            {
                path = "/not-a-repository",
                target = "refs/heads/main",
                freshnessToken = FreshnessToken,
                providerRevision = Revision,
            }));
        using var stale = await engine.SendAsync(
            "analysis.start",
            "desktop-stale",
            JsonSerializer.Serialize(new
            {
                path = "/not-a-repository",
                target = "refs/heads/main",
                freshnessToken = FreshnessToken,
                providerRevision = "rev-deepseek-stale-012345",
            }));

        var profile = get.RootElement.GetProperty("result").GetProperty("profile");
        Assert.Equal("configured", get.RootElement.GetProperty("result").GetProperty("state").GetString());
        Assert.Equal(Revision, profile.GetProperty("revision").GetString());
        Assert.True(profile.GetProperty("keySaved").GetBoolean());
        Assert.Equal("https://api.deepseek.com/v1", profile.GetProperty("destination").GetString());
        Assert.DoesNotContain(SentinelKey, get.RootElement.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(
            "repository.pathNotFound",
            Assert.Single(matching.RootElement.GetProperty("errors").EnumerateArray()).GetProperty("code").GetString());
        Assert.Equal(
            ProviderSettingsErrorCode.StaleRevision,
            Assert.Single(stale.RootElement.GetProperty("errors").EnumerateArray()).GetProperty("code").GetString());
    }

    /// <summary>Verifies desktop get reports an unreadable file and remove accepts its recovery revision.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopModeReportsUnreadableProfileAndRemovesItWithTheRecoveryRevision()
    {
        await using var engine = ProtocolTestEngine.Start(engineArguments: ["--desktop"]);
        var profilePath = Path.Combine(engine.LocalStateDirectory, ProviderSettingsStoreConstants.ProfileFileName);
        await File.WriteAllTextAsync(profilePath, "not a profile", TestContext.Current.CancellationToken);

        using var get = await engine.SendAsync("providerSettings.get", "desktop-unreadable", "{}");
        var recoveryRevision = get.RootElement.GetProperty("result").GetProperty("recoveryRevision").GetString();
        using var remove = await engine.SendAsync(
            "providerSettings.remove",
            "desktop-remove",
            JsonSerializer.Serialize(new { expectedRevision = recoveryRevision }));
        using var afterRemove = await engine.SendAsync("providerSettings.get", "desktop-after-remove", "{}");

        Assert.Equal("unreadable", get.RootElement.GetProperty("result").GetProperty("state").GetString());
        Assert.Equal(64, recoveryRevision!.Length);
        Assert.Equal("removed", remove.RootElement.GetProperty("result").GetProperty("state").GetString());
        Assert.Equal("absent", afterRemove.RootElement.GetProperty("result").GetProperty("state").GetString());
    }

    private static async Task WriteProfileAsync(ProtocolTestEngine engine, ProviderProfile profile)
    {
        var profilePath = Path.Combine(engine.LocalStateDirectory, ProviderSettingsStoreConstants.ProfileFileName);
        await File.WriteAllBytesAsync(
            profilePath,
            ProviderProfileJson.Serialize(profile),
            TestContext.Current.CancellationToken);
    }
}
