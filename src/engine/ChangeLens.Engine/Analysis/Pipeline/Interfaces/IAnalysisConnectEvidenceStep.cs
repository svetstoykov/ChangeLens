using ChangeLens.Engine.Analysis.Pipeline.Models;

namespace ChangeLens.Engine.Analysis.Pipeline.Interfaces;

/// <summary>
///     Defines related-test discovery, evidence-graph construction, context disclosure, and binder assembly for one run.
/// </summary>
internal interface IAnalysisConnectEvidenceStep
{
    /// <summary>
    ///     Asynchronously discovers related tests, builds the graph, discloses evidence, and assembles the binder for
    ///     <paramref name="runId" />.
    /// </summary>
    /// <param name="runId">The taken run identifier.</param>
    /// <param name="collectOutput">The completed evidence-collection output. Cannot be <see langword="null" />.</param>
    /// <param name="userCancellationToken">The token that is canceled when the user requests cancellation.</param>
    /// <returns>
    ///     A task whose result contains the step outcome and, on completion, the <see cref="ConnectEvidenceStepOutput" />.
    /// </returns>
    Task<AnalysisStepResult<ConnectEvidenceStepOutput>> ExecuteAsync(
        Guid runId, CollectEvidenceStepOutput collectOutput, CancellationToken userCancellationToken);
}
