namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Defines the fixed semantic stage order presented for an active analysis run.
/// </summary>
public enum AnalysisStage
{
    /// <summary>Freezing the comparison snapshot manifest.</summary>
    Capturing,

    /// <summary>Reading the captured manifests to profile the repository stack.</summary>
    UnderstandingRepository,

    /// <summary>Analyzing the change anatomy, extracting symbols, and ranking correspondence.</summary>
    CollectingEvidence,

    /// <summary>Discovering related tests, building the evidence graph, and binding the disclosed evidence.</summary>
    ConnectingEvidence,

    /// <summary>Running the curator and optional reviewer to assemble the change story.</summary>
    AssemblingStory,

    /// <summary>Validating the drafts, checking claims, and publishing the reading model.</summary>
    ValidatingAndPublishing,
}
