namespace ChangeLens.Engine.AnalysisRuns.Constants;

/// <summary>Provides stable protocol identifiers for discovered analysis facts.</summary>
internal static class AnalysisFactKind
{
    /// <summary>The fact kind for the changed files captured in the snapshot.</summary>
    internal const string ChangedFilesCaptured = "changedFilesCaptured";

    /// <summary>The fact kind for uncommitted files excluded from analysis.</summary>
    internal const string ExcludedUncommittedFiles = "excludedUncommittedFiles";

    /// <summary>The fact kind for the repository ecosystems detected from captured manifests.</summary>
    internal const string RepositoryStackDetected = "repositoryStackDetected";

    /// <summary>The fact kind for the changed declarations parsed during symbol extraction.</summary>
    internal const string ChangedSymbolsExtracted = "changedSymbolsExtracted";

    /// <summary>The fact kind for the test cases statically linked to changed files.</summary>
    internal const string RelatedTestsLinked = "relatedTestsLinked";

    /// <summary>The fact kind for the correspondence candidates ranked for the change.</summary>
    internal const string CorrespondenceCandidates = "correspondenceCandidates";

    /// <summary>The fact kind for the evidence nodes disclosed to the curator.</summary>
    internal const string DisclosedEvidenceNodes = "disclosedEvidenceNodes";

    /// <summary>The fact kind for the draft items removed during validation.</summary>
    internal const string ValidationRemovals = "validationRemovals";

    /// <summary>The maximum protocol length of one fact detail.</summary>
    internal const int MaximumDetailLength = 512;
}
