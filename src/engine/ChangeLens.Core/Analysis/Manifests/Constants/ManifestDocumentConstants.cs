namespace ChangeLens.Core.Analysis.Manifests.Constants;

internal static class ManifestDocumentConstants
{
    internal const int MaximumNodes = 10_000;
    internal const string InvalidDocument = "manifests.invalid_document";
    internal const string NodeLimitExceeded = "manifests.node_limit_exceeded";
    internal const string ParseTimedOut = "manifests.parse_timed_out";
    internal const string DocumentTooLarge = "manifests.document_too_large";
    internal const string JsonExtension = ".json";
}
