using ChangeLens.Engine.Analysis.Extensions;
using ChangeLens.Engine.AnalysisRuns.Extensions;
using ChangeLens.Engine.Comparisons.Extensions;
using ChangeLens.Engine.EngineStatus.Extensions;
using ChangeLens.Engine.Hosting.Extensions;
using ChangeLens.Engine.Hosting.Models;
using ChangeLens.Engine.Logging.Constants;
using ChangeLens.Engine.Logging.Extensions;
using ChangeLens.Engine.Preferences.Extensions;
using ChangeLens.Engine.Protocol.Extensions;
using ChangeLens.Engine.ProviderSettings.Extensions;
using ChangeLens.Engine.Repositories.Extensions;
using ChangeLens.Infrastructure.LocalState.Constants;
using ChangeLens.Infrastructure.ModelCompletion.Constants;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ChangeLens.Engine.IntegrationTests.Hosting.Support;

/// <summary>
///     Creates in-process Engine hosts isolated from the developer's environment and configuration.
/// </summary>
internal static class EngineTestHostBuilder
{
    /// <summary>
    ///     Creates an empty host builder that reads only the shipped <c>appsettings.json</c>.
    /// </summary>
    /// <remarks>
    ///     The builder uses the <c>Production</c> environment and drops environment-variable configuration, so a
    ///     developer's <c>DOTNET_ENVIRONMENT</c>, <c>appsettings.Development.json</c>, and <c>ChangeLens__</c>
    ///     variables never reach a test.
    /// </remarks>
    /// <returns>An isolated host builder with no Engine registrations.</returns>
    internal static HostApplicationBuilder CreateIsolated()
    {
        var builder = Host.CreateApplicationBuilder(
            new HostApplicationBuilderSettings
            {
                ContentRootPath = AppContext.BaseDirectory,
                EnvironmentName = Environments.Production,
            });
        foreach (var source in builder.Configuration.Sources.OfType<EnvironmentVariablesConfigurationSource>().ToArray())
        {
            builder.Configuration.Sources.Remove(source);
        }

        return builder;
    }

    /// <summary>
    ///     Creates an isolated host builder composed exactly as <c>Program.cs</c> composes the Engine.
    /// </summary>
    /// <remarks>
    ///     Local state, logs, and a missing API key file all live under <paramref name="localStateDirectory" />, so no
    ///     test reads a real key or writes outside its own directory.
    /// </remarks>
    /// <param name="localStateDirectory">The directory that owns local state and logs. Cannot be <see langword="null" />.</param>
    /// <param name="settings">Configuration overrides applied before composition, or <see langword="null" />.</param>
    /// <param name="launchMode">The process launch mode, or <see langword="null" /> for the standalone host.</param>
    /// <param name="configureServices">
    ///     A test-only service substitution applied after production composition, or <see langword="null" />.
    /// </param>
    /// <returns>The composed builder, ready for test substitutions, startup validation, and <c>Build</c>.</returns>
    internal static HostApplicationBuilder CreateComposed(
        string localStateDirectory,
        IReadOnlyDictionary<string, string?>? settings = null,
        EngineLaunchMode? launchMode = null,
        Action<IServiceCollection>? configureServices = null)
    {
        ArgumentNullException.ThrowIfNull(localStateDirectory);

        var builder = CreateIsolated();
        builder.Configuration[LocalStateConstants.DirectoryConfigurationKey] = localStateDirectory;
        builder.Configuration[EngineLoggingConstants.FileDirectoryConfigurationKey] = Path.Combine(localStateDirectory, "logs");
        builder.Configuration[ModelCompletionConfigurationConstants.ApiKeyFileKey] = Path.Combine(localStateDirectory, "missing-secrets.env");
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            builder.Configuration[key] = value;
        }

        builder.ConfigureContainer(
            new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }),
            static _ => { });
        builder.AddEngineLogging();
        builder.AddRuntimeServices(launchMode);
        builder.AddLocalStateServices();
        builder.AddProviderSettingsServices();
        builder.AddPreferenceServices();
        builder.AddEngineStatusServices();
        builder.AddRepositoryServices();
        builder.AddComparisonServices();
        builder.AddAnalysisServices(launchMode);
        builder.AddAnalysisRunServices(launchMode);
        builder.AddProtocolServices();
        builder.AddActionHandlers();
        configureServices?.Invoke(builder.Services);
        return builder;
    }
}
