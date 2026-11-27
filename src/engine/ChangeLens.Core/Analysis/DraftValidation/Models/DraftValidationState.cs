using ChangeLens.Core.Analysis.EvidenceBinder.Helpers;
using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.Analysis.Shared.Models;
using EvidenceBinderModel = ChangeLens.Core.Analysis.EvidenceBinder.Models.EvidenceBinder;

namespace ChangeLens.Core.Analysis.DraftValidation.Models;

/// <summary>
///     Holds the disclosed binder facts and the removals and counts accumulated while one draft is validated.
/// </summary>
/// <remarks>
///     One instance serves a single <c>Validate</c> call and is not thread-safe.
/// </remarks>
internal sealed class DraftValidationState
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DraftValidationState" /> class from one binder's disclosures.
    /// </summary>
    /// <param name="binder">The binder whose evidence and contract bound the draft. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="binder" /> is <see langword="null" />.</exception>
    internal DraftValidationState(EvidenceBinderModel binder)
    {
        ArgumentNullException.ThrowIfNull(binder);
        this.NodeIds = binder.Evidence.Select(node => node.NodeId).ToHashSet(StringComparer.Ordinal);
        this.EdgeIds = binder.MatchEdges.Select(edge => edge.EdgeId).ToHashSet(StringComparer.Ordinal);
        this.MatchGraph = MatchEdgeGraph.Build(binder.MatchEdges);
        this.Limits = binder.Contract.Limits;
    }

    /// <summary>
    ///     Gets the evidence node ids the binder disclosed.
    /// </summary>
    internal HashSet<string> NodeIds { get; }

    /// <summary>
    ///     Gets the match edge ids the binder disclosed.
    /// </summary>
    internal HashSet<string> EdgeIds { get; }

    /// <summary>
    ///     Gets the graph of disclosed match edges used to check <c>supersedes</c> relationships.
    /// </summary>
    internal MatchEdgeGraph MatchGraph { get; }

    /// <summary>
    ///     Gets the mechanical curator limits from the binder contract.
    /// </summary>
    internal CuratorLimits Limits { get; }

    /// <summary>
    ///     Gets the removals recorded so far, in validation order.
    /// </summary>
    internal List<ValidationRemoval> Removals { get; } = [];

    /// <summary>
    ///     Gets or sets the number of cited node or edge ids the binder never disclosed.
    /// </summary>
    internal int InvalidReferenceCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of relationships whose kind is outside the closed vocabulary.
    /// </summary>
    internal int InvalidKindCount { get; set; }

    /// <summary>
    ///     Gets or sets the number of relationships removed because an endpoint's evidence is not cited.
    /// </summary>
    internal int UncitedEndpointCount { get; set; }

    /// <summary>
    ///     Records one removal.
    /// </summary>
    /// <param name="scope">The kind of item that was removed. Cannot be <see langword="null" />.</param>
    /// <param name="id">The item identifier or validation location. Cannot be <see langword="null" />.</param>
    /// <param name="reason">The rule that removed the item. Cannot be <see langword="null" />.</param>
    internal void Remove(string scope, string id, string reason) => this.Removals.Add(new ValidationRemoval(scope, id, reason));
}
