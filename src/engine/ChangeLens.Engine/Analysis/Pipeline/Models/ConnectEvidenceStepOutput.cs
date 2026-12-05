using ChangeLens.Core.Analysis.ChangeAnatomy.Models;
using ChangeLens.Core.Analysis.ContextPolicy.Models;
using ChangeLens.Core.Analysis.Correspondence.Models;
using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.RepositoryProfile.Models;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Models;
using EvidenceBinderModel = ChangeLens.Core.Analysis.EvidenceBinder.Models.EvidenceBinder;
using EvidenceGraphModel = ChangeLens.Core.Analysis.EvidenceGraph.Models.EvidenceGraph;

namespace ChangeLens.Engine.Analysis.Pipeline.Models;

/// <summary>
///     Represents the immutable handoff produced when the evidence-connection step completes.
/// </summary>
/// <param name="Detail">The run detail observed at capture. Cannot be <see langword="null" />.</param>
/// <param name="Capture">The committed snapshot capture. Cannot be <see langword="null" />.</param>
/// <param name="Profile">The detected repository stack profile. Cannot be <see langword="null" />.</param>
/// <param name="Anatomy">The analyzed change anatomy. Cannot be <see langword="null" />.</param>
/// <param name="Ranking">The correspondence ranking. Cannot be <see langword="null" />.</param>
/// <param name="Symbols">The parsed changed-symbol summary. Cannot be <see langword="null" />.</param>
/// <param name="Graph">The evidence graph. Cannot be <see langword="null" />.</param>
/// <param name="Policy">The context policy outcome. Cannot be <see langword="null" />.</param>
/// <param name="Binder">The assembled evidence binder. Cannot be <see langword="null" />.</param>
/// <param name="RelatedTests">The statically discovered related tests. Cannot be <see langword="null" />.</param>
internal sealed record ConnectEvidenceStepOutput(
    AnalysisRunDetail Detail,
    SnapshotCapture Capture,
    RepositoryStackProfile Profile,
    ChangeAnatomy Anatomy,
    CorrespondenceRanking Ranking,
    ChangedSymbolSummary Symbols,
    EvidenceGraphModel Graph,
    ContextPolicyOutcome Policy,
    EvidenceBinderModel Binder,
    RelatedTestDiscovery RelatedTests);
