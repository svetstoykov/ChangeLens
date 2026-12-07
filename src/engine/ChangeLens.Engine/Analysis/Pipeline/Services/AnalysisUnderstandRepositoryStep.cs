using ChangeLens.Core.Analysis.RepositoryProfile.Interfaces;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Engine.Analysis.Pipeline.Helpers;
using ChangeLens.Engine.Analysis.Pipeline.Interfaces;
using ChangeLens.Engine.Analysis.Pipeline.Models;

namespace ChangeLens.Engine.Analysis.Pipeline.Services;

/// <summary>
///     Reads the captured manifests and profiles the repository stack for one analysis run.
/// </summary>
/// <remarks>
///     Registered as a scoped service. The implementation may depend on services registered with any lifetime and does
///     not need to be thread-safe.
/// </remarks>
/// <param name="store">The durable analysis run store. Cannot be <see langword="null" />.</param>
/// <param name="profileService">The repository stack profiler. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisUnderstandRepositoryStep(
    IAnalysisRunStore store,
    IRepositoryProfileService profileService) : IAnalysisUnderstandRepositoryStep
{
    /// <inheritdoc />
    public async Task<AnalysisStepResult<UnderstandRepositoryStepOutput>> ExecuteAsync(
        Guid runId, CaptureStepOutput captureOutput, CancellationToken userCancellationToken)
    {
        var detail = captureOutput.Detail;
        var profileResult = await profileService.AnalyzeAsync(
            detail.Repository.CanonicalPath, captureOutput.Capture.Manifest, userCancellationToken);
        if (profileResult.IsFailure)
        {
            return AnalysisStepResult<UnderstandRepositoryStepOutput>.Failed(
                AnalysisStepId.UnderstandRepository, profileResult.Errors);
        }

        var profile = profileResult.Data!;
        var summary = string.IsNullOrWhiteSpace(profile.StackSummary)
            ? "No declared ecosystem detected"
            : profile.StackSummary;
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.RecordDetectedStackAsync(runId, profile.EcosystemCount, summary, CancellationToken.None),
            "record the detected repository stack");
        return AnalysisStepResult<UnderstandRepositoryStepOutput>.Completed(
            new AnalysisRunStepOutcome(AnalysisStepId.UnderstandRepository, AnalysisRunStepState.Succeeded, null),
            new UnderstandRepositoryStepOutput(detail, captureOutput.Capture, profile));
    }
}
