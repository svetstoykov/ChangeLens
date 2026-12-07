using System.Diagnostics;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Engine.Analysis.Pipeline.Helpers;
using ChangeLens.Engine.Analysis.Pipeline.Interfaces;
using ChangeLens.Engine.Analysis.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Engine.Analysis.Pipeline.Services;

/// <summary>
///     Orchestrates the deterministic analysis pipeline through six stages: capture the frozen change, understand the
///     repository, collect evidence, connect evidence, assemble the story, and validate and publish the reading model.
/// </summary>
/// <remarks>
///     <para>
///         The assembling stage runs curation and optional review concurrently through
///         <see cref="IAnalysisCurationCoordinator" /> and the validating stage publishes the resulting reading model through
///         <see cref="IAnalysisPublicationStep" />. The user cancellation token reaches every step call; the shutdown token
///         is observed only between steps so engine shutdown leaves the active row for startup recovery to interrupt.
///     </para>
///     <para>
///         Registered as a scoped service. The implementation may depend on services registered with any lifetime and
///         does not need to be thread-safe.
///     </para>
/// </remarks>
/// <param name="store">The durable analysis run store. Cannot be <see langword="null" />.</param>
/// <param name="captureStep">The capture step collaborator. Cannot be <see langword="null" />.</param>
/// <param name="understandRepositoryStep">The repository-profile step collaborator. Cannot be <see langword="null" />.</param>
/// <param name="collectEvidenceStep">The evidence-collection step collaborator. Cannot be <see langword="null" />.</param>
/// <param name="connectEvidenceStep">The evidence-connection step collaborator. Cannot be <see langword="null" />.</param>
/// <param name="curationCoordinator">The curation coordinator collaborator. Cannot be <see langword="null" />.</param>
/// <param name="publicationStep">The publication step collaborator. Cannot be <see langword="null" />.</param>
/// <param name="timeProvider">The time provider used for step and terminal timestamps. Cannot be <see langword="null" />.</param>
/// <param name="logger">The pipeline logger. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisPipeline(
    IAnalysisRunStore store,
    IAnalysisCaptureStep captureStep,
    IAnalysisUnderstandRepositoryStep understandRepositoryStep,
    IAnalysisCollectEvidenceStep collectEvidenceStep,
    IAnalysisConnectEvidenceStep connectEvidenceStep,
    IAnalysisCurationCoordinator curationCoordinator,
    IAnalysisPublicationStep publicationStep,
    TimeProvider timeProvider,
    ILogger<AnalysisPipeline> logger) : IAnalysisPipeline
{
    /// <inheritdoc />
    public async Task RunAsync(Guid runId, CancellationToken userCancellationToken, CancellationToken shutdownToken)
    {
        var runStartedAt = Stopwatch.GetTimestamp();
        var plan = BuildPlan();
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.EstablishStepPlanAsync(runId, plan, CancellationToken.None), "establish the step plan");

        var currentState = AnalysisRunState.Capturing;
        var limitationCount = 0;

        var (captureOutput, captureLimited) = await this.ExecutePlannedStepAsync(
            runId, plan[0], currentState, () => captureStep.ExecuteAsync(runId, userCancellationToken),
            userCancellationToken, shutdownToken, runStartedAt);
        if (captureOutput is null)
        {
            return;
        }

        if (captureLimited)
        {
            limitationCount++;
        }

        currentState = StateFor(plan[0].Stage);

        var (repositoryOutput, repositoryLimited) = await this.ExecutePlannedStepAsync(
            runId, plan[1], currentState, () => understandRepositoryStep.ExecuteAsync(runId, captureOutput, userCancellationToken),
            userCancellationToken, shutdownToken, runStartedAt);
        if (repositoryOutput is null)
        {
            return;
        }

        if (repositoryLimited)
        {
            limitationCount++;
        }

        currentState = StateFor(plan[1].Stage);

        var (collectOutput, collectLimited) = await this.ExecutePlannedStepAsync(
            runId, plan[2], currentState,
            () => collectEvidenceStep.ExecuteAsync(runId, repositoryOutput, userCancellationToken),
            userCancellationToken, shutdownToken, runStartedAt);
        if (collectOutput is null)
        {
            return;
        }

        if (collectLimited)
        {
            limitationCount++;
        }

        currentState = StateFor(plan[2].Stage);

        var (connectOutput, connectLimited) = await this.ExecutePlannedStepAsync(
            runId, plan[3], currentState,
            () => connectEvidenceStep.ExecuteAsync(runId, collectOutput, userCancellationToken),
            userCancellationToken, shutdownToken, runStartedAt);
        if (connectOutput is null)
        {
            return;
        }

        if (connectLimited)
        {
            limitationCount++;
        }

        currentState = StateFor(plan[3].Stage);

        var (curationOutput, curationLimited) = await this.ExecutePlannedStepAsync(
            runId, plan[4], currentState,
            () => curationCoordinator.ExecuteAsync(runId, connectOutput.Binder, userCancellationToken),
            userCancellationToken, shutdownToken, runStartedAt);
        if (curationOutput is null)
        {
            return;
        }

        if (curationLimited)
        {
            limitationCount++;
        }

        currentState = StateFor(plan[4].Stage);

        var (projection, publicationLimited) = await this.ExecutePlannedStepAsync(
            runId, plan[5], currentState,
            () => publicationStep.ExecuteAsync(runId, connectOutput, curationOutput, userCancellationToken),
            userCancellationToken, shutdownToken, runStartedAt);
        if (projection is null)
        {
            return;
        }

        if (publicationLimited)
        {
            limitationCount++;
        }

        currentState = StateFor(plan[5].Stage);
        if (shutdownToken.IsCancellationRequested)
        {
            return;
        }

        if (userCancellationToken.IsCancellationRequested)
        {
            await this.CommitCancelledAsync(runId, runStartedAt);
            return;
        }

        var terminal = new AnalysisTerminalSummary(
            limitationCount > 0 ? AnalysisTerminalKind.CompletedWithLimitations : AnalysisTerminalKind.Completed,
            this.Now(), limitationCount > 0 ? limitationCount : null, null);
        if (!await this.CommitTerminalAsync(runId, terminal, projection))
        {
            return;
        }

        logger.LogInformation(
            "Analysis run {RunId} reached terminal {TerminalKind} with {LimitationCount} limitation(s) in {ElapsedMilliseconds:0.000} ms.",
            runId, terminal.Kind, limitationCount, Stopwatch.GetElapsedTime(runStartedAt).TotalMilliseconds);
    }

    private async Task<(TOutput? Output, bool HadLimitation)> ExecutePlannedStepAsync<TOutput>(
        Guid runId, AnalysisRunStepPlanEntry entry, AnalysisRunState currentState, Func<Task<AnalysisStepResult<TOutput>>> executeStep,
        CancellationToken userCancellationToken, CancellationToken shutdownToken, long runStartedAt)
        where TOutput : class
    {
        if (shutdownToken.IsCancellationRequested)
        {
            return (null, false);
        }

        if (userCancellationToken.IsCancellationRequested)
        {
            await this.CommitCancelledAsync(runId, runStartedAt);
            return (null, false);
        }

        var nextState = StateFor(entry.Stage);
        if (nextState != currentState)
        {
            await this.TransitionStageAsync(runId, currentState, nextState);
        }

        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.BeginStepAsync(runId, entry.StepId, this.Now(), CancellationToken.None), $"begin step {entry.StepId}");

        AnalysisStepResult<TOutput> stepResult;
        try
        {
            stepResult = await executeStep();
        }
        catch (OperationCanceledException) when (userCancellationToken.IsCancellationRequested)
        {
            stepResult = AnalysisStepResult<TOutput>.Cancelled(entry.StepId);
        }

        var outcome = stepResult.Outcome;
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.FinishStepAsync(runId, outcome, this.Now(), CancellationToken.None), $"finish step {entry.StepId}");

        if (outcome.State is AnalysisRunStepState.Failed)
        {
            var failed = new AnalysisTerminalSummary(
                AnalysisTerminalKind.Failed, this.Now(), null, outcome.Code ?? AnalysisFailureCode.UnexpectedFailure);
            if (await this.CommitTerminalAsync(runId, failed, null))
            {
                logger.LogWarning(
                    "Analysis run {RunId} failed at step {StepId} with {FailureCode} after {ElapsedMilliseconds:0.000} ms.",
                    runId, entry.StepId, failed.FailureCode, Stopwatch.GetElapsedTime(runStartedAt).TotalMilliseconds);
            }

            return (null, false);
        }

        if (outcome.State is AnalysisRunStepState.Cancelled)
        {
            await this.CommitCancelledAsync(runId, runStartedAt);
            return (null, false);
        }

        var output = stepResult.Output
            ?? throw new InvalidOperationException($"The analysis pipeline completed step {entry.StepId} without producing an output.");
        return (output, outcome.State is AnalysisRunStepState.SucceededWithLimitations);
    }

    private async Task TransitionStageAsync(Guid runId, AnalysisRunState currentState, AnalysisRunState nextState)
    {
        var observedState = AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.TransitionStageAsync(runId, currentState, nextState, this.Now(), CancellationToken.None),
            $"transition the run stage from {currentState} to {nextState}");
        if (observedState != nextState)
        {
            throw new InvalidOperationException(
                $"The analysis pipeline observed an unexpected run state drift to {observedState} while transitioning from "
                + $"{currentState} to {nextState}.");
        }
    }

    private async Task CommitCancelledAsync(Guid runId, long runStartedAt)
    {
        var terminal = new AnalysisTerminalSummary(AnalysisTerminalKind.Cancelled, this.Now(), null, null);
        if (await this.CommitTerminalAsync(runId, terminal, null))
        {
            logger.LogInformation(
                "Analysis run {RunId} committed Cancelled after observing durable cancellation in {ElapsedMilliseconds:0.000} ms.",
                runId, Stopwatch.GetElapsedTime(runStartedAt).TotalMilliseconds);
        }
    }

    private async Task<bool> CommitTerminalAsync(Guid runId, AnalysisTerminalSummary terminal, AnalysisReadingProjection? projection)
    {
        var committed = AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.CommitTerminalAsync(runId, terminal, projection, CancellationToken.None), $"commit terminal {terminal.Kind}");
        if (!committed)
        {
            logger.LogWarning("Analysis run {RunId} was already terminal when {TerminalKind} was observed.", runId, terminal.Kind);
        }

        return committed;
    }

    private long Now() => timeProvider.GetUtcNow().ToUnixTimeMilliseconds();

    private static IReadOnlyList<AnalysisRunStepPlanEntry> BuildPlan() =>
    [
        new(AnalysisStepId.Capture, "engine", "lifecycle", 0, AnalysisStage.Capturing),
        new(AnalysisStepId.UnderstandRepository, "engine", "lifecycle", 1, AnalysisStage.UnderstandingRepository),
        new(AnalysisStepId.CollectEvidence, "engine", "lifecycle", 2, AnalysisStage.CollectingEvidence),
        new(AnalysisStepId.ConnectEvidence, "engine", "lifecycle", 3, AnalysisStage.ConnectingEvidence),
        new(AnalysisStepId.AssembleStory, "engine", "lifecycle", 4, AnalysisStage.AssemblingStory),
        new(AnalysisStepId.ValidateAndPublish, "engine", "lifecycle", 5, AnalysisStage.ValidatingAndPublishing),
    ];

    private static AnalysisRunState StateFor(AnalysisStage stage) => stage switch
    {
        AnalysisStage.Capturing => AnalysisRunState.Capturing,
        AnalysisStage.UnderstandingRepository => AnalysisRunState.UnderstandingRepository,
        AnalysisStage.CollectingEvidence => AnalysisRunState.CollectingEvidence,
        AnalysisStage.ConnectingEvidence => AnalysisRunState.ConnectingEvidence,
        AnalysisStage.AssemblingStory => AnalysisRunState.AssemblingStory,
        AnalysisStage.ValidatingAndPublishing => AnalysisRunState.ValidatingAndPublishing,
        _ => throw new ArgumentOutOfRangeException(nameof(stage)),
    };
}
