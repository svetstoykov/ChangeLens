namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Defines the durable lifecycle state of an analysis run.
/// </summary>
public enum AnalysisRunState
{
    /// <summary>The run is durably accepted and awaiting the processor to take it.</summary>
    PendingCapture,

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

    /// <summary>The run completed with no limitations.</summary>
    Completed,

    /// <summary>The run completed with one or more recorded limitations.</summary>
    CompletedWithLimitations,

    /// <summary>The run stopped after a durable cancellation request.</summary>
    Cancelled,

    /// <summary>The run stopped after an unexpected pipeline failure.</summary>
    Failed,

    /// <summary>An earlier processor session left the run non-terminal; startup recovery classified it.</summary>
    Interrupted,
}
