using System.Text.Json.Nodes;
using System.Text.Json;
using ChangeLens.Engine.Analysis.ReadingModel.Constants;

namespace ChangeLens.Engine.Analysis.ReadingModel.Helpers;

/// <summary>
///     Upgrades a stored reading model document written before findings or review failure reasons existed to the current shape.
/// </summary>
/// <remarks>
///     A document that lacks both <c>findings</c> and <c>review</c> is upgraded to no findings and a review that was not
///     run. A document that carries both and whose <c>review</c> object lacks <c>failureReason</c> gains a null one. A
///     document that carries exactly one of them, or that is not a readable JSON object, is returned unchanged so strict
///     parsing rejects it.
/// </remarks>
internal static class StoredReadingModelUpgrader
{
    private const string FindingsProperty = "findings";
    private const string ReviewProperty = "review";
    private const string FailureReasonProperty = "failureReason";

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

            if (parsed.ContainsKey(FindingsProperty) || parsed.ContainsKey(ReviewProperty))
            {
                if (parsed.ContainsKey(FindingsProperty) && parsed[ReviewProperty] is JsonObject review && !review.ContainsKey(FailureReasonProperty))
                {
                    review[FailureReasonProperty] = null;
                    return parsed.ToJsonString();
                }

                return json;
            }

            document = parsed;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            return json;
        }

        document[FindingsProperty] = new JsonArray();
        document[ReviewProperty] = new JsonObject
        {
            ["status"] = ReadingModelProtocolConstants.ReviewStatusNotRun,
            ["recommendation"] = null,
            ["withheldCount"] = 0,
            [FailureReasonProperty] = null,
        };
        return document.ToJsonString();
    }
}
