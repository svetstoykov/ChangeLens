using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Engine.Analysis.Pipeline.Models;

namespace ChangeLens.Engine.Analysis.Pipeline.Interfaces;

/// <summary>
///     Defines validation, claim checking, structural publication, and protocol projection for one curated analysis run.
/// </summary>
internal interface IAnalysisPublicationStep
{
    /// <summary>
    ///     Asynchronously validates, publishes, structures, records validation removals, and projects the poll response
    ///     payload within the transport budget.
    /// </summary>
    /// <param name="runId">The taken run identifier.</param>
    /// <param name="connection">The evidence-connection output. Cannot be <see langword="null" />.</param>
    /// <param name="curation">The curation step output. Cannot be <see langword="null" />.</param>
    /// <param name="userCancellationToken">The token that is canceled when the user requests cancellation.</param>
    /// <returns>
    ///     A task whose result contains the validate-and-publish step outcome and, on completion, the renderable
    ///     <see cref="AnalysisReadingProjection" />.
    /// </returns>
    Task<AnalysisStepResult<AnalysisReadingProjection>> ExecuteAsync(
        Guid runId, ConnectEvidenceStepOutput connection, CurationStepOutput curation, CancellationToken userCancellationToken);
}
