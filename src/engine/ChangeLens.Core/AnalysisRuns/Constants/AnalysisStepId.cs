namespace ChangeLens.Core.AnalysisRuns.Constants;

/// <summary>
///     Provides the stable step identifiers for the analysis pipeline plan.
/// </summary>
public static class AnalysisStepId
{
    /// <summary>The step that captures and commits the frozen snapshot manifest.</summary>
    public const string Capture = "analysis.lifecycle.capture";

    /// <summary>The step that reads the captured manifests and profiles the repository stack.</summary>
    public const string UnderstandRepository = "analysis.lifecycle.understandRepository";

    /// <summary>The step that analyzes the change anatomy, extracts symbols, and ranks correspondence.</summary>
    public const string CollectEvidence = "analysis.lifecycle.collectEvidence";

    /// <summary>The step that discovers related tests, builds the graph, disclosed evidence, and binder.</summary>
    public const string ConnectEvidence = "analysis.lifecycle.connectEvidence";

    /// <summary>The step that runs the curator and optional reviewer to assemble the change story.</summary>
    public const string AssembleStory = "analysis.lifecycle.assembleStory";

    /// <summary>The step that validates, checks claims, structures, and publishes the reading model.</summary>
    public const string ValidateAndPublish = "analysis.lifecycle.validateAndPublish";
}
