using System.Diagnostics;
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

    /// <summary>
    ///     Verifies desktop mode ignores configured completion settings and refuses a start without a profile, while never
    ///     opening the configured key file even when reading it would block the process.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopModeWithoutAProfileReturnsAbsentAndRefusesStart()
    {
        using var keyDirectory = new TemporaryDirectory();
        var keyPath = CreateBlockingKeyFile(keyDirectory);
        await using var engine = ProtocolTestEngine.Start(
            environment: new Dictionary<string, string?>
            {
                ["ChangeLens__Analysis__ModelCompletion__BaseUrl"] = "https://example.invalid/v1",
                ["ChangeLens__Analysis__ModelCompletion__Model"] = "configured-model",
                ["ChangeLens__Analysis__ModelCompletion__ApiKeyFile"] = keyPath,
            },
            engineArguments: ["--desktop"]);

        await engine.StandardInput.WriteLineAsync(
            """{"protocolVersion":1,"requestId":"desktop-get","action":"providerSettings.get","parameters":{}}""");
        using var get = JsonDocument.Parse(
            await engine.ReadResponseLineAsync(TimeSpan.FromSeconds(10)));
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

    // A FIFO blocks its reader until a writer appears, so an accidental key-file read hangs the engine and fails this test.
    private static string CreateBlockingKeyFile(TemporaryDirectory directory)
    {
        Assert.SkipUnless(
            !OperatingSystem.IsWindows(),
            "A Unix FIFO is required to prove the engine never opens the configured key file.");
        var path = Path.Combine(directory.DirectoryPath, "blocking-secrets.env");
        var startInfo = new ProcessStartInfo("mkfifo")
        {
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add(path);
        using var mkfifo = Process.Start(startInfo)
            ?? throw new InvalidOperationException("The mkfifo process did not start.");
        mkfifo.WaitForExit();
        Assert.True(mkfifo.ExitCode == 0, $"Creating the blocking key file failed: {mkfifo.StandardError.ReadToEnd()}");
        return path;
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
