using System.Text.Json.Nodes;
using System.Text.Json;
using ChangeLens.Engine.Analysis.ReadingModel.Constants;

namespace ChangeLens.Engine.Analysis.ReadingModel.Helpers;

/// <summary>
///     Upgrades a stored reading model document written before findings, review failure reasons, or structural evidence
///     existed to the current shape.
/// </summary>
/// <remarks>
///     A document that lacks both <c>findings</c> and <c>review</c> is upgraded to no findings and a review that was not
///     run. A document that carries both and whose <c>review</c> object lacks <c>failureReason</c> gains a null one. A
///     document that lacks <c>structural</c> gains the empty <c>notAnalyzed</c> section. A document that carries exactly
///     one of findings and review, or that is not a readable JSON object, is returned unchanged so strict parsing rejects
///     it.
/// </remarks>
internal static class StoredReadingModelUpgrader
{
    private const string FindingsProperty = "findings";
    private const string ReviewProperty = "review";
    private const string FailureReasonProperty = "failureReason";
    private const string StructuralProperty = "structural";
    private const string StatusProperty = "status";
    private const string UnsupportedChangedFileCountProperty = "unsupportedChangedFileCount";
    private const string RepositoryProfileProperty = "repositoryProfile";
    private const string EcosystemsProperty = "ecosystems";
    private const string MarkersProperty = "markers";
    private const string CitationSymbolsProperty = "citationSymbols";
    private const string RelatedTestsProperty = "relatedTests";
    private const string TotalLinkedFilesProperty = "totalLinkedFiles";
    private const string TotalLinkedCasesProperty = "totalLinkedCases";
    private const string TruncatedProperty = "truncated";
    private const string FilesProperty = "files";

    /// <summary>Returns the stored reading model JSON in the current shape.</summary>
    /// <param name="json">The stored reading model JSON. Cannot be <see langword="null" />.</param>
    /// <returns>The upgraded JSON, or <paramref name="json" /> when no upgrade applies.</returns>
    internal static string Upgrade(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        JsonObject document;
        try
        {
            if (JsonNode.Parse(json) is not JsonObject parsed)
            {
                return json;
            }

            document = parsed;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            return json;
        }

        try
        {
            var hasFindings = document.ContainsKey(FindingsProperty);
            var hasReview = document.ContainsKey(ReviewProperty);
            if (hasFindings != hasReview)
            {
                return json;
            }

            var changed = false;
            if (!hasFindings)
            {
                document[FindingsProperty] = new JsonArray();
                document[ReviewProperty] = new JsonObject
                {
                    [StatusProperty] = ReadingModelProtocolConstants.ReviewStatusNotRun,
                    ["recommendation"] = null,
                    ["withheldCount"] = 0,
                    [FailureReasonProperty] = null,
                };
                changed = true;
            }
            else if (document[ReviewProperty] is JsonObject review && !review.ContainsKey(FailureReasonProperty))
            {
                review[FailureReasonProperty] = null;
                changed = true;
            }

            if (!document.ContainsKey(StructuralProperty))
            {
                document[StructuralProperty] = CreateEmptyStructure();
                changed = true;
            }

            return changed ? document.ToJsonString() : json;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            return json;
        }
    }

    private static JsonObject CreateEmptyStructure() => new()
    {
        [StatusProperty] = ReadingModelProtocolConstants.StructureStatusNotAnalyzed,
        [UnsupportedChangedFileCountProperty] = 0,
        [RepositoryProfileProperty] = new JsonObject
        {
            [EcosystemsProperty] = new JsonArray(),
            [MarkersProperty] = new JsonArray(),
        },
        [CitationSymbolsProperty] = new JsonArray(),
        [RelatedTestsProperty] = new JsonObject
        {
            [TotalLinkedFilesProperty] = 0,
            [TotalLinkedCasesProperty] = 0,
            [TruncatedProperty] = false,
            [FilesProperty] = new JsonArray(),
        },
    };
}
