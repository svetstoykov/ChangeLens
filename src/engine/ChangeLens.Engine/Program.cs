using ChangeLens.Core.LocalState.Interfaces;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.Analysis.Extensions;
using ChangeLens.Engine.AnalysisRuns.Extensions;
using ChangeLens.Engine.Comparisons.Extensions;
using ChangeLens.Engine.EngineStatus.Extensions;
using ChangeLens.Engine.Hosting.Constants;
using ChangeLens.Engine.Hosting.Extensions;
using ChangeLens.Engine.Hosting.Helpers;
using ChangeLens.Engine.Hosting.Models;
using ChangeLens.Engine.Logging.Extensions;
using ChangeLens.Engine.Preferences.Extensions;
using ChangeLens.Engine.Protocol.Extensions;
using ChangeLens.Engine.ProviderSettings.Extensions;
using ChangeLens.Engine.Repositories.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var launchMode = new EngineLaunchMode(
    args.Any(argument => string.Equals(argument, EngineProcessConstants.DesktopLaunchArgument, StringComparison.Ordinal)));
var hostArguments = args
    .Where(argument => !string.Equals(argument, EngineProcessConstants.DesktopLaunchArgument, StringComparison.Ordinal))
    .ToArray();
var builder = Host.CreateApplicationBuilder(
    new HostApplicationBuilderSettings { Args = hostArguments, ContentRootPath = AppContext.BaseDirectory });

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

EngineStartupValidator.Validate(builder.Services);

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(EngineProcessConstants.ApplicationName);

try
{
    // Local state must be ready before the protocol host reads its first request, so it is initialized once, up
    // front, instead of gating every action behind a per-request readiness check.
    Result initializationResult;
    await using (var bootScope = host.Services.CreateAsyncScope())
    {
        var localStateInitializer = bootScope.ServiceProvider.GetRequiredService<ILocalStateInitializer>();
        initializationResult = await localStateInitializer.InitializeAsync(CancellationToken.None);
    }

    if (initializationResult.IsFailure)
    {
        logger.LogCritical("The engine cannot start because local state failed to initialize. Errors: {ErrorCodes}",
            initializationResult.Errors.Select(error => error.Code));
        return EngineProcessConstants.UnexpectedFailureExitCode;
    }

    await host.RunAsync();
    return Environment.ExitCode;
}
catch (Exception exception)
{
    logger.LogCritical(exception, EngineProcessConstants.UnexpectedTerminationLogMessage);
    return EngineProcessConstants.UnexpectedFailureExitCode;
}
