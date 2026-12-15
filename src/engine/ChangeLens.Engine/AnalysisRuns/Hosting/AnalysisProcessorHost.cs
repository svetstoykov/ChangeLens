using System.Diagnostics;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Engine.Analysis.Pipeline.Interfaces;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Interfaces;
using ChangeLens.Engine.Hosting.Models;
using ChangeLens.Engine.ProviderSettings.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Engine.AnalysisRuns.Hosting;

/// <summary>
///     Interrupts orphaned analysis run state at startup, then takes and processes pending runs one at a time.
/// </summary>
/// <remarks>
///     <para>
///         This singleton hosted service starts before <c>EngineProtocolHost</c>, so its recovery completes before
///         protocol requests can be read.
///     </para>
///     <para>
///         It retains bounded task ownership and shutdown state only. Wake-up and cancellation signalling belongs to
///         <see cref="IAnalysisProcessorControl" />, and each run resolves scoped services from a fresh scope.
///     </para>
/// </remarks>
/// <param name="processorControl">The processor wake-up and cancellation control. Cannot be <see langword="null" />.</param>
/// <param name="serviceScopeFactory">The factory that creates per-run async scopes. Cannot be <see langword="null" />.</param>
/// <param name="providerProfilePin">The revision shared by outstanding desktop runs. Cannot be <see langword="null" />.</param>
/// <param name="launchMode">The process launch mode. Cannot be <see langword="null" />.</param>
/// <param name="timeProvider">The time provider used for recovery and terminal timestamps. Cannot be <see langword="null" />.</param>
/// <param name="logger">The processor lifecycle logger. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisProcessorHost(
    IAnalysisProcessorControl processorControl,
    IServiceScopeFactory serviceScopeFactory,
    IProviderProfilePin providerProfilePin,
    EngineLaunchMode launchMode,
    TimeProvider timeProvider,
    ILogger<AnalysisProcessorHost> logger) : IHostedService, IDisposable
{
    private readonly CancellationTokenSource _shutdownSource = new();
    private Task? _processorLoopTask;

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        await using (var recoveryScope = serviceScopeFactory.CreateAsyncScope())
        {
            var store = recoveryScope.ServiceProvider.GetRequiredService<IAnalysisRunStore>();
            var interruptedResult = await store.InterruptActiveRunsAsync(timeProvider.GetUtcNow().ToUnixTimeMilliseconds(), cancellationToken);

            if (interruptedResult.IsFailure)
            {
                throw new InvalidOperationException(
                    "Analysis processor recovery failed; the engine cannot start with ambiguous run state. Errors: " +
                    string.Join(", ", interruptedResult.Errors.Select(error => error.Code)) + ".");
            }
        }

        logger.LogInformation(
            "The analysis processor completed startup recovery in {ElapsedMilliseconds:0.000} ms.",
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        this._processorLoopTask = this.RunProcessorLoopAsync(this._shutdownSource.Token);
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await this._shutdownSource.CancelAsync();

        if (this._processorLoopTask is not null)
        {
            try
            {
                await this._processorLoopTask.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    /// <inheritdoc />
    public void Dispose() => this._shutdownSource.Dispose();

    private async Task RunProcessorLoopAsync(CancellationToken shutdownToken)
    {
        while (!shutdownToken.IsCancellationRequested)
        {
            try
            {
                await this.FinalizeCancelledPendingRunsAsync();

                Guid? runId;
                while (!shutdownToken.IsCancellationRequested && (runId = await this.ClaimNextPendingRunAsync()) is not null)
                {
                    await this.ExecuteRunAsync(runId.Value, shutdownToken);
                }
            }
            catch (OperationCanceledException) when (shutdownToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The analysis processor loop failed for one iteration and will retry.");
            }

            await this.WaitForNextIterationAsync(shutdownToken);
        }
    }

    private async Task WaitForNextIterationAsync(CancellationToken shutdownToken)
    {
        using var fallbackSource = CancellationTokenSource.CreateLinkedTokenSource(shutdownToken);
        fallbackSource.CancelAfter(AnalysisProcessorConstants.DatabaseFallbackInterval);

        try
        {
            await processorControl.WaitForPendingWorkAsync(fallbackSource.Token);
        }
        catch (OperationCanceledException) when (!shutdownToken.IsCancellationRequested)
        {
        }
    }

    private async Task FinalizeCancelledPendingRunsAsync()
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IAnalysisRunStore>();

        var finalizeResult = await store.FinalizeCancelledPendingRunsAsync(timeProvider.GetUtcNow().ToUnixTimeMilliseconds(), CancellationToken.None);
        if (finalizeResult.IsFailure)
        {
            logger.LogError(
                "The analysis processor could not finalize cancelled pending runs with errors {ErrorCodes}.",
                finalizeResult.Errors.Select(error => error.Code));
        }
    }

    private async Task<Guid?> ClaimNextPendingRunAsync()
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IAnalysisRunStore>();
        var takePendingAnalysis = await store.TakeNextPendingAsync(CancellationToken.None);

        if (takePendingAnalysis.IsFailure)
        {
            logger.LogError(
                "The analysis processor could not take pending work with errors {ErrorCodes}.",
                takePendingAnalysis.Errors.Select(error => error.Code));
            return null;
        }

        return takePendingAnalysis.Data;
    }

    private async Task ExecuteRunAsync(Guid runId, CancellationToken shutdownToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IAnalysisRunStore>();
        var profileContext = scope.ServiceProvider.GetRequiredService<IProviderProfileContext>();
        var runToken = processorControl.BeginRun(runId);
        try
        {
            var getDetails = await store.GetDetailAsync(runId, CancellationToken.None);
            if (getDetails.IsFailure)
            {
                logger.LogError(
                    "The analysis processor could not re-read taken run {RunId} with errors {ErrorCodes}.",
                    runId, getDetails.Errors.Select(error => error.Code));

                return;
            }

            var runDetails = getDetails.Data!;
            if (runDetails.CancellationRequested)
            {
                processorControl.RequestRunCancellation(runId);
            }

            if (launchMode.IsDesktop && !await this.TryPrepareDesktopProfileAsync(scope.ServiceProvider, profileContext, runId))
            {
                return;
            }

            logger.LogInformation("Analysis processor took run {RunId}.", runId);
            var pipeline = scope.ServiceProvider.GetRequiredService<IAnalysisPipeline>();
            await pipeline.RunAsync(runId, runToken, shutdownToken);
        }
        catch (OperationCanceledException) when (shutdownToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "Analysis run {RunId} stopped because the engine is shutting down after {ElapsedMilliseconds:0.000} ms.",
                runId, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        }
        catch (OperationCanceledException) when (runToken.IsCancellationRequested)
        {
            var terminal = new AnalysisTerminalSummary(
                AnalysisTerminalKind.Cancelled,
                timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
                null,
                null);
            await this.RecordTerminalAsync(store, runId, terminal, "cancellation", LogLevel.Debug);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Analysis run {RunId} pipeline failed with an unexpected exception.", runId);

            var terminal = new AnalysisTerminalSummary(
                AnalysisTerminalKind.Failed,
                timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
                null,
                AnalysisFailureCode.UnexpectedFailure);

            await this.RecordTerminalAsync(store, runId, terminal, "unexpected failure", LogLevel.Warning);
        }
        finally
        {
            profileContext.Clear();
            processorControl.EndRun(runId);
        }
    }

    private async Task<bool> TryPrepareDesktopProfileAsync(
        IServiceProvider services,
        IProviderProfileContext profileContext,
        Guid runId)
    {
        var pinRevision = providerProfilePin.Revision;
        var profileStore = services.GetRequiredService<IProviderProfileStore>();
        var stateResult = await profileStore.ReadStateAsync(CancellationToken.None);
        var profile = stateResult.IsSuccess ? stateResult.Data!.Profile : null;
        if (stateResult.IsFailure
            || profile is null
            || !string.Equals(profile.Revision, pinRevision, StringComparison.Ordinal))
        {
            var terminal = new AnalysisTerminalSummary(
                AnalysisTerminalKind.Failed,
                timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
                null,
                ProviderSettingsErrorCode.Changed);
            var store = services.GetRequiredService<IAnalysisRunStore>();
            await this.RecordTerminalAsync(store, runId, terminal, "provider profile mismatch", LogLevel.Warning);
            return false;
        }

        profileContext.Set(profile);
        return true;
    }

    private async Task RecordTerminalAsync(IAnalysisRunStore store, Guid runId, AnalysisTerminalSummary terminal, string reason,
        LogLevel alreadyTerminalLevel)
    {
        var terminalResult = await store.CommitTerminalAsync(runId, terminal, null, CancellationToken.None);
        if (terminalResult.IsFailure)
        {
            logger.LogError("The analysis processor could not record {Reason} for run {RunId} with errors {ErrorCodes}.", reason, runId,
                terminalResult.Errors.Select(error => error.Code));
        }
        else if (!terminalResult.Data)
        {
            logger.Log(alreadyTerminalLevel, "Analysis run {RunId} was already terminal when {Reason} was observed.", runId, reason);
        }
    }
}
