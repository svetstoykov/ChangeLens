using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Engine.Hosting.Helpers;
using ChangeLens.Engine.IntegrationTests.Hosting.Support;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings;

/// <summary>
///     Verifies the Engine composition registers the scoped file-backed provider profile store.
/// </summary>
public sealed class ProviderSettingsCompositionTests
{
    /// <summary>
    ///     Verifies the store is scoped, writes into the resolved local-state folder, and reads the profile back.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ComposedHost_ResolvesScopedStoreFromTheLocalStateFolder()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var builder = EngineTestHostBuilder.CreateComposed(temporaryDirectory.DirectoryPath);
        EngineStartupValidator.Validate(builder.Services);
        using var host = builder.Build();
        var profile = new ProviderProfile(
            ProviderSettingsConstants.CurrentVersion,
            "rev-1",
            ProviderSettingsConstants.OpenRouterProvider,
            ProviderSettingsConstants.ApiKeyConnection,
            "provider/model-1",
            200_000,
            8_192,
            ApiKey: "sk-test-SENTINEL-0001");

        await using var firstScope = host.Services.CreateAsyncScope();
        var store = firstScope.ServiceProvider.GetRequiredService<IProviderProfileStore>();
        var repeatedStore = firstScope.ServiceProvider.GetRequiredService<IProviderProfileStore>();
        await using var secondScope = host.Services.CreateAsyncScope();
        var secondStore = secondScope.ServiceProvider.GetRequiredService<IProviderProfileStore>();

        var write = await store.WriteAsync(profile, TestContext.Current.CancellationToken);
        var read = await store.ReadAsync(TestContext.Current.CancellationToken);

        Assert.Same(store, repeatedStore);
        Assert.NotSame(store, secondStore);
        Assert.True(write.IsSuccess);
        Assert.True(read.IsSuccess);
        Assert.Equal(profile, read.Data);
        Assert.True(File.Exists(
            Path.Combine(temporaryDirectory.DirectoryPath, ProviderSettingsStoreConstants.ProfileFileName)));
    }
}
