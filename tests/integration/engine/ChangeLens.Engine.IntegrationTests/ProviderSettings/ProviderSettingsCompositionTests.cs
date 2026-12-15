using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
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

    /// <summary>
    ///     Verifies the composed host registers the catalog source and model query service as singletons over the
    ///     embedded snapshot.
    /// </summary>
    [Fact]
    public void ComposedHost_ResolvesSingletonCatalogServices()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var builder = EngineTestHostBuilder.CreateComposed(temporaryDirectory.DirectoryPath);
        EngineStartupValidator.Validate(builder.Services);
        using var host = builder.Build();

        var source = host.Services.GetRequiredService<IProviderModelCatalogSource>();
        var queryService = host.Services.GetRequiredService<IProviderModelQueryService>();
        var openRouter = queryService.List(ProviderSettingsConstants.OpenRouterProvider);
        var local = queryService.List(ProviderSettingsConstants.LocalProvider);

        Assert.Same(source, host.Services.GetRequiredService<IProviderModelCatalogSource>());
        Assert.Same(queryService, host.Services.GetRequiredService<IProviderModelQueryService>());
        Assert.True(source.Read().IsSuccess);
        Assert.True(openRouter.IsSuccess);
        Assert.NotEmpty(openRouter.Data!.Models);
        Assert.True(openRouter.Data.AllowsManualEntry);
        Assert.True(local.IsSuccess);
        Assert.Empty(local.Data!.Models);
        Assert.True(local.Data.AllowsManualEntry);
    }

    /// <summary>
    ///     Verifies every model in the shipped snapshot passes the shared validator under the composed binder configuration.
    /// </summary>
    [Fact]
    public void ComposedHost_ValidatesBundledCatalogWithConfiguredBinderBudget()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var builder = EngineTestHostBuilder.CreateComposed(temporaryDirectory.DirectoryPath);
        using var host = builder.Build();
        var snapshot = host.Services.GetRequiredService<IProviderModelCatalogSource>().Read().Data!;
        var binderOptions = host.Services.GetRequiredService<EvidenceBinderOptions>();

        var failures = snapshot.Models
            .Where(model => ProviderModelValidator.Validate(
                new ProviderModelSelection(
                    model.Provider,
                    model.Identifier,
                    model.ContextWindowTokens,
                    model.MaxOutputTokens,
                    model.InputLimitTokens),
                snapshot,
                binderOptions).IsFailure)
            .Select(model => $"{model.Provider}/{model.Identifier}")
            .ToArray();

        Assert.Empty(failures);
    }
}
