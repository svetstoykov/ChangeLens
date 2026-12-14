using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.Hosting.Helpers;
using ChangeLens.Engine.IntegrationTests.AnalysisRuns.Support;
using ChangeLens.Engine.IntegrationTests.Hosting.Support;
using ChangeLens.Engine.ProviderSettings.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings.Support;

/// <summary>
///     Builds a production-composed engine host with a controlled analysis-run store and connection-test completion.
/// </summary>
internal sealed class ProviderSettingsTestHost : IAsyncDisposable
{
    private readonly TemporaryDirectory _temporaryDirectory;
    private IHost? _host;

    private ProviderSettingsTestHost(IHost host, TemporaryDirectory temporaryDirectory)
    {
        this._host = host;
        this._temporaryDirectory = temporaryDirectory;
    }

    /// <summary>Gets the initialized production-composed engine host.</summary>
    internal IHost Host => this._host ?? throw new ObjectDisposedException(nameof(ProviderSettingsTestHost));

    /// <summary>Gets the local-state folder that owns the provider profile file.</summary>
    internal string LocalStateDirectory => this._temporaryDirectory.DirectoryPath;

    /// <summary>
    ///     Creates an initialized host whose provider settings service sees the supplied active-work state and probe reply.
    /// </summary>
    /// <param name="hasActiveOrPending">The active-work answer, or <see langword="null" /> for none.</param>
    /// <param name="probe">The connection-test reply, or <see langword="null" /> for a successful <c>{"ok":true}</c> reply.</param>
    /// <param name="useRealProbe">Whether the real model-completion adapter answers the connection test.</param>
    /// <param name="configureServices">An additional test-only service substitution, or <see langword="null" />.</param>
    /// <returns>The initialized host fixture.</returns>
    internal static ProviderSettingsTestHost Create(
        Func<CancellationToken, Task<Result<bool>>>? hasActiveOrPending = null,
        Func<ModelCompletionRequest, Result<ModelCompletion>>? probe = null,
        bool useRealProbe = false,
        Action<IServiceCollection>? configureServices = null)
    {
        var temporaryDirectory = new TemporaryDirectory();
        var builder = EngineTestHostBuilder.CreateComposed(
            temporaryDirectory.DirectoryPath,
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IAnalysisRunStore>(_ => new StubAnalysisRunStore(
                    hasActiveOrPending: hasActiveOrPending ?? (_ => Task.FromResult(Result.Success(false))))));
                if (!useRealProbe)
                {
                    var responder = probe ?? (_ => Result.Success(ProbeAcknowledgement()));
                    services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(
                        _ => new ProbeModelCompletionClient(responder)));
                }

                configureServices?.Invoke(services);
            });
        EngineStartupValidator.Validate(builder.Services);
        var host = builder.Build();
        return new ProviderSettingsTestHost(host, temporaryDirectory);
    }

    /// <summary>
    ///     Runs one action against the scoped provider settings service and profile store.
    /// </summary>
    /// <typeparam name="TResult">The action result.</typeparam>
    /// <param name="action">The action body. Cannot be <see langword="null" />.</param>
    /// <returns>A task whose result is the action result.</returns>
    internal async Task<TResult> UseAsync<TResult>(
        Func<IProviderSettingsService, IProviderProfileStore, Task<TResult>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        await using var scope = this.Host.Services.CreateAsyncScope();
        return await action(
            scope.ServiceProvider.GetRequiredService<IProviderSettingsService>(),
            scope.ServiceProvider.GetRequiredService<IProviderProfileStore>());
    }

    /// <summary>Reads every engine log file written so far into this host's local-state folder.</summary>
    /// <returns>The concatenated log text, or an empty string when no log file has been written.</returns>
    internal string ReadLogText()
    {
        var logDirectory = Path.Combine(this.LocalStateDirectory, "logs");
        return Directory.Exists(logDirectory)
            ? string.Join('\n', Directory.GetFiles(logDirectory, "*.log").Select(ReadSharedText))
            : string.Empty;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        this._host?.Dispose();
        this._host = null;
        this._temporaryDirectory.Dispose();
        return ValueTask.CompletedTask;
    }

    private static string ReadSharedText(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static ModelCompletion ProbeAcknowledgement() => new(
        "probe-model",
        "{\"ok\":true}",
        1,
        null,
        null,
        null,
        null,
        false);
}
