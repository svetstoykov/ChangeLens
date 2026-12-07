using ChangeLens.Engine.Analysis.Pipeline.Models;

namespace ChangeLens.Engine.Analysis.Pipeline.Interfaces;

/// <summary>
///     Defines repository stack profiling for one captured run.
/// </summary>
internal interface IAnalysisUnderstandRepositoryStep
{
    /// <summary>
    ///     Asynchronously reads the captured manifests and profiles the repository stack for <paramref name="runId" />.
    /// </summary>
    /// <param name="runId">The taken run identifier.</param>
    /// <param name="captureOutput">The completed capture output. Cannot be <see langword="null" />.</param>
    /// <param name="userCancellationToken">The token that is canceled when the user requests cancellation.</param>
    /// <returns>
    ///     A task whose result contains the step outcome and, on completion, the
    ///     <see cref="UnderstandRepositoryStepOutput" />.
    /// </returns>
    Task<AnalysisStepResult<UnderstandRepositoryStepOutput>> ExecuteAsync(
        Guid runId, CaptureStepOutput captureOutput, CancellationToken userCancellationToken);
}
