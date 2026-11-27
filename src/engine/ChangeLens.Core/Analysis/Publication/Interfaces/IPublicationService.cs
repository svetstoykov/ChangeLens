using ChangeLens.Core.Analysis.Publication.Models;
using ChangeLens.Core.Results.Models;
using EvidenceBinderModel = ChangeLens.Core.Analysis.EvidenceBinder.Models.EvidenceBinder;
using EvidenceGraphModel = ChangeLens.Core.Analysis.EvidenceGraph.Models.EvidenceGraph;

namespace ChangeLens.Core.Analysis.Publication.Interfaces;

/// <summary>Publishes validated curator output into the reading model and evidence frontier.</summary>
public interface IPublicationService
{
    /// <summary>Asynchronously publishes one validated analysis.</summary>
    /// <param name="request">The publication request.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the publication outcome or a failure.
    /// </returns>
    Task<Result<PublicationOutcome>> PublishAsync(PublicationRequest request, CancellationToken cancellationToken);

    /// <summary>Rebuilds a reading model from an already published explanation without repairing shapes or checking claims again.</summary>
    /// <param name="explanation">The published explanation of an earlier publication.</param>
    /// <param name="binder">The disclosed evidence binder.</param>
    /// <param name="graph">The complete evidence graph.</param>
    /// <param name="review">The review result to publish with the explanation.</param>
    /// <returns>The reading model.</returns>
    ReadingModel Rebuild(PublishedExplanation explanation, EvidenceBinderModel binder, EvidenceGraphModel graph, PublicationReview review);
}
