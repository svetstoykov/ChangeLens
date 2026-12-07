namespace ChangeLens.Engine.Analysis.ReadingModel.Constants;

/// <summary>Provides the closed protocol vocabularies of the published reading model and validation removals.</summary>
internal static class ReadingModelProtocolConstants
{
    /// <summary>The <c>walk</c> track shape.</summary>
    internal const string ShapeWalk = "walk";

    /// <summary>The <c>participantMap</c> track shape.</summary>
    internal const string ShapeParticipantMap = "participantMap";

    /// <summary>The <c>purposeCards</c> track shape.</summary>
    internal const string ShapePurposeCards = "purposeCards";

    /// <summary>The <c>participantList</c> track shape.</summary>
    internal const string ShapeParticipantList = "participantList";

    /// <summary>The <c>unchecked</c> citation trust level.</summary>
    internal const string TrustUnchecked = "unchecked";

    /// <summary>The <c>derived</c> citation trust level.</summary>
    internal const string TrustDerived = "derived";

    /// <summary>The <c>checked</c> citation trust level.</summary>
    internal const string TrustChecked = "checked";

    /// <summary>The <c>before</c> comparison side.</summary>
    internal const string SideBefore = "before";

    /// <summary>The <c>after</c> comparison side.</summary>
    internal const string SideAfter = "after";

    /// <summary>The <c>fileNotRead</c> limitation kind.</summary>
    internal const string LimitationFileNotRead = "fileNotRead";

    /// <summary>The <c>fileNotQuoted</c> limitation kind.</summary>
    internal const string LimitationFileNotQuoted = "fileNotQuoted";

    /// <summary>The <c>uncommittedWorkExcluded</c> limitation kind.</summary>
    internal const string LimitationUncommittedWorkExcluded = "uncommittedWorkExcluded";

    /// <summary>The <c>checkerNotRun</c> assurance kind.</summary>
    internal const string AssuranceCheckerNotRun = "checkerNotRun";

    /// <summary>The <c>checkerFailed</c> assurance kind.</summary>
    internal const string AssuranceCheckerFailed = "checkerFailed";

    /// <summary>The <c>testsNotExecuted</c> assurance kind.</summary>
    internal const string AssuranceTestsNotExecuted = "testsNotExecuted";

    /// <summary>The <c>buildNotExecuted</c> assurance kind.</summary>
    internal const string AssuranceBuildNotExecuted = "buildNotExecuted";

    /// <summary>The <c>repositoryNotFullyRead</c> assurance kind.</summary>
    internal const string AssuranceRepositoryNotFullyRead = "repositoryNotFullyRead";

    /// <summary>The <c>claimNotCited</c> assurance kind.</summary>
    internal const string AssuranceClaimNotCited = "claimNotCited";

    /// <summary>The <c>duplicateClaimId</c> assurance kind.</summary>
    internal const string AssuranceDuplicateClaimId = "duplicateClaimId";

    /// <summary>The <c>reviewNotRun</c> assurance kind.</summary>
    internal const string AssuranceReviewNotRun = "reviewNotRun";

    /// <summary>The <c>reviewFailed</c> assurance kind.</summary>
    internal const string AssuranceReviewFailed = "reviewFailed";

    /// <summary>The <c>reviewTooLarge</c> assurance kind.</summary>
    internal const string AssuranceReviewTooLarge = "reviewTooLarge";

    /// <summary>The <c>critical</c> finding severity.</summary>
    internal const string SeverityCritical = "critical";

    /// <summary>The <c>warning</c> finding severity.</summary>
    internal const string SeverityWarning = "warning";

    /// <summary>The <c>info</c> finding severity.</summary>
    internal const string SeverityInfo = "info";

    /// <summary>The <c>ran</c> review status.</summary>
    internal const string ReviewStatusRan = "ran";

    /// <summary>The <c>notRun</c> review status.</summary>
    internal const string ReviewStatusNotRun = "notRun";

    /// <summary>The <c>failed</c> review status.</summary>
    internal const string ReviewStatusFailed = "failed";

    /// <summary>The <c>tooLarge</c> review status.</summary>
    internal const string ReviewStatusTooLarge = "tooLarge";

    /// <summary>The <c>outputLimit</c> review failure reason.</summary>
    internal const string FailureReasonOutputLimit = "outputLimit";

    /// <summary>The <c>emptyReply</c> review failure reason.</summary>
    internal const string FailureReasonEmptyReply = "emptyReply";

    /// <summary>The <c>parseFailure</c> review failure reason.</summary>
    internal const string FailureReasonParseFailure = "parseFailure";

    /// <summary>The <c>timeout</c> review failure reason.</summary>
    internal const string FailureReasonTimeout = "timeout";

    /// <summary>The <c>providerError</c> review failure reason.</summary>
    internal const string FailureReasonProviderError = "providerError";

    /// <summary>The <c>defectsToFix</c> review recommendation.</summary>
    internal const string RecommendationDefectsToFix = "defectsToFix";

    /// <summary>The <c>issuesWorthAddressing</c> review recommendation.</summary>
    internal const string RecommendationIssuesWorthAddressing = "issuesWorthAddressing";

    /// <summary>The <c>noDefectsFound</c> review recommendation.</summary>
    internal const string RecommendationNoDefectsFound = "noDefectsFound";

    /// <summary>The <c>noDefectsConfirmed</c> review recommendation.</summary>
    internal const string RecommendationNoDefectsConfirmed = "noDefectsConfirmed";

    /// <summary>The <c>fileNotRead</c> omission source kind.</summary>
    internal const string OmissionFileNotRead = "fileNotRead";

    /// <summary>The <c>noEvidenceSelected</c> omission source kind.</summary>
    internal const string OmissionNoEvidenceSelected = "noEvidenceSelected";

    /// <summary>The <c>policyExcluded</c> omission source kind.</summary>
    internal const string OmissionPolicyExcluded = "policyExcluded";

    /// <summary>The <c>track</c> validation removal scope.</summary>
    internal const string RemovalScopeTrack = "track";

    /// <summary>The <c>participant</c> validation removal scope.</summary>
    internal const string RemovalScopeParticipant = "participant";

    /// <summary>The <c>relationship</c> validation removal scope.</summary>
    internal const string RemovalScopeRelationship = "relationship";

    /// <summary>The <c>statement</c> validation removal scope.</summary>
    internal const string RemovalScopeStatement = "statement";

    /// <summary>The <c>finding</c> validation removal scope.</summary>
    internal const string RemovalScopeFinding = "finding";

    /// <summary>The <c>analyzed</c> structural status.</summary>
    internal const string StructureStatusAnalyzed = "analyzed";

    /// <summary>The <c>partialLanguages</c> structural status.</summary>
    internal const string StructureStatusPartialLanguages = "partialLanguages";

    /// <summary>The <c>noSupportedLanguages</c> structural status.</summary>
    internal const string StructureStatusNoSupportedLanguages = "noSupportedLanguages";

    /// <summary>The <c>notAnalyzed</c> structural status.</summary>
    internal const string StructureStatusNotAnalyzed = "notAnalyzed";

    /// <summary>The <c>changed</c> related-test link kind.</summary>
    internal const string LinkKindChanged = "changed";

    /// <summary>The <c>symbolReference</c> related-test link kind.</summary>
    internal const string LinkKindSymbolReference = "symbolReference";

    /// <summary>The <c>filenameMatch</c> related-test link kind.</summary>
    internal const string LinkKindFilenameMatch = "filenameMatch";

    /// <summary>The <c>type</c> symbol kind.</summary>
    internal const string SymbolKindType = "type";

    /// <summary>The <c>interface</c> symbol kind.</summary>
    internal const string SymbolKindInterface = "interface";

    /// <summary>The <c>method</c> symbol kind.</summary>
    internal const string SymbolKindMethod = "method";

    /// <summary>The <c>function</c> symbol kind.</summary>
    internal const string SymbolKindFunction = "function";

    /// <summary>The <c>property</c> symbol kind.</summary>
    internal const string SymbolKindProperty = "property";

    /// <summary>The <c>field</c> symbol kind.</summary>
    internal const string SymbolKindField = "field";

    /// <summary>The <c>module</c> symbol kind.</summary>
    internal const string SymbolKindModule = "module";

    /// <summary>The <c>constant</c> symbol kind.</summary>
    internal const string SymbolKindConstant = "constant";

    /// <summary>The maximum number of citation symbols published in the structural section.</summary>
    internal const int MaximumCitationSymbols = 4_000;

    /// <summary>The maximum number of related-test files published in the structural section.</summary>
    internal const int MaximumRelatedTestFiles = 40;

    /// <summary>The maximum protocol length of one symbol, test, or linked-symbol name.</summary>
    internal const int MaximumSymbolNameLength = 512;

    /// <summary>The omission source kinds the protocol accepts.</summary>
    internal static readonly IReadOnlySet<string> OmissionSourceKinds =
        new HashSet<string>([OmissionFileNotRead, OmissionNoEvidenceSelected, OmissionPolicyExcluded], StringComparer.Ordinal);

    /// <summary>The validation removal scopes the protocol accepts.</summary>
    internal static readonly IReadOnlySet<string> RemovalScopes = new HashSet<string>(
        [RemovalScopeTrack, RemovalScopeParticipant, RemovalScopeRelationship, RemovalScopeStatement, RemovalScopeFinding],
        StringComparer.Ordinal);
}
