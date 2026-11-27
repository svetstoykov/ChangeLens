using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.Analysis.Shared.Constants;
using ChangeLens.Core.Analysis.Snapshots.Models;
using EvidenceBinderModel = ChangeLens.Core.Analysis.EvidenceBinder.Models.EvidenceBinder;

namespace ChangeLens.Engine.IntegrationTests.Analysis.EvidenceBinder.Support;

/// <summary>
///     Assembles controlled binders around caller-built evidence for validation tests.
/// </summary>
internal static class FixtureBinderBuilder
{
    /// <summary>Gets the curator limits fixture binders use unless a test supplies its own.</summary>
    internal static CuratorLimits DefaultLimits { get; } = new(8, 8, 8, 8, 200, CuratorContractConstants.IdFormat);

    /// <summary>
    ///     Creates a binder that discloses exactly the supplied evidence and match edges under the closed curator contract.
    /// </summary>
    /// <param name="evidence">The evidence nodes to disclose.</param>
    /// <param name="matchEdges">The match edges to disclose.</param>
    /// <param name="limits">The curator limits, or <see langword="null" /> for <see cref="DefaultLimits" />.</param>
    /// <returns>A binder containing only controlled fixture data.</returns>
    internal static EvidenceBinderModel Create(
        IReadOnlyList<BinderEvidence> evidence, IReadOnlyList<BinderMatchEdge> matchEdges, CuratorLimits? limits = null)
    {
        var contract = new BinderContract(CuratorContractConstants.RelationshipKinds, CuratorContractConstants.TrackShapes, limits ?? DefaultLimits);
        return new EvidenceBinderModel(
            new BinderComparison(
                Guid.Empty, "target", "target-revision", "head-revision", "merge-base", 0, new ExcludedUncommittedCounts(0, 0, 0, 0, 0)),
            null,
            [],
            evidence,
            matchEdges,
            new BinderOrientation([]),
            contract,
            [],
            new BinderDiagnostics(0, 0, 0, 0, false, [], evidence.Count, 0, 0, matchEdges.Count, 0, 0, 0, []));
    }
}
