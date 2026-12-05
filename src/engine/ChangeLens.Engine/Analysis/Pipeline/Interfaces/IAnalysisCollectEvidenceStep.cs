using ChangeLens.Engine.Analysis.Pipeline.Models;

namespace ChangeLens.Engine.Analysis.Pipeline.Interfaces;

/// <summary>
///     Defines change-anatomy, symbol-extraction, and correspondence analysis for one captured run.
/// </summary>
internal interface IAnalysisCollectEvidenceStep
{
    /// <summary>
    ///     Asynchronously analyzes the anatomy, extracts changed symbols, and ranks correspondence for
    ///     <paramref name="runId" />.
    /// </summary>
    /// <param name="runId">The taken run identifier.</param>
    /// <param name="repositoryOutput">The completed repository-profile output. Cannot be <see langword="null" />.</param>
    /// <param name="userCancellationToken">The token that is canceled when the user requests cancellation.</param>
    /// <returns>
    ///     A task whose result contains the step outcome and, on completion, the <see cref="CollectEvidenceStepOutput" />.
    /// </returns>
    Task<AnalysisStepResult<CollectEvidenceStepOutput>> ExecuteAsync(
        Guid runId, UnderstandRepositoryStepOutput repositoryOutput, CancellationToken userCancellationToken);
}
