using System.Text.Json;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol.Support;

/// <summary>
///     Provides exact shape and correlation assertions for real-process protocol responses.
/// </summary>
internal static class ProtocolResponseAssertions
{
    private static readonly string[] AnalysisRunSummaryProperties =
    [
        "runId",
        "state",
        "repository",
        "comparison",
        "requestedAt",
        "captureStartedAt",
        "capturedAt",
        "snapshotId",
        "cancellationRequested",
        "changeContextProvided",
        "facts",
        "terminal",
        "interruptedAt",
        "interruptionReason",
        "readingModel",
        "validationRemovals",
    ];

    /// <summary>Asserts an exact result envelope and returns its result value.</summary>
    /// <param name="response">The protocol response.</param>
    /// <param name="requestId">The expected request correlation identifier.</param>
    /// <returns>The result value.</returns>
    internal static JsonElement AssertResultEnvelope(JsonDocument response, string requestId)
    {
        var root = response.RootElement;
        AssertExactProperties(root, "protocolVersion", "type", "requestId", "result");
        Assert.Equal(1, root.GetProperty("protocolVersion").GetInt32());
        Assert.Equal("result", root.GetProperty("type").GetString());
        Assert.Equal(requestId, root.GetProperty("requestId").GetString());
        return root.GetProperty("result");
    }

    /// <summary>Asserts an exact error envelope and returns its error array.</summary>
    /// <param name="response">The protocol response.</param>
    /// <param name="requestId">The expected request correlation identifier.</param>
    /// <returns>The error array.</returns>
    internal static JsonElement AssertErrorEnvelope(JsonDocument response, string requestId)
    {
        var root = response.RootElement;
        AssertExactProperties(root, "protocolVersion", "type", "requestId", "errors");
        Assert.Equal(1, root.GetProperty("protocolVersion").GetInt32());
        Assert.Equal("error", root.GetProperty("type").GetString());
        Assert.Equal(requestId, root.GetProperty("requestId").GetString());
        return root.GetProperty("errors");
    }

    /// <summary>Asserts the exact analysis-run summary shape.</summary>
    /// <param name="summary">The analysis-run summary.</param>
    internal static void AssertAnalysisRunSummary(JsonElement summary)
    {
        AssertExactProperties(summary, AnalysisRunSummaryProperties);
        AssertExactProperties(summary.GetProperty("repository"), "repositoryId", "displayName", "canonicalPath", "head");
        var comparison = summary.GetProperty("comparison");
        AssertExactProperties(
            comparison,
            comparison.TryGetProperty("source", out _)
                ? ["target", "targetRevision", "freshnessToken", "source"]
                : ["target", "targetRevision", "freshnessToken"]);
        Assert.Equal(JsonValueKind.Array, summary.GetProperty("facts").ValueKind);
    }

    /// <summary>Asserts an object contains exactly the expected property names.</summary>
    /// <param name="element">The JSON object.</param>
    /// <param name="expectedNames">The exact expected property names.</param>
    internal static void AssertExactProperties(JsonElement element, params string[] expectedNames)
    {
        var actualNames = element.EnumerateObject()
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(expectedNames.Order(StringComparer.Ordinal), actualNames);
    }

    /// <summary>Gets the code of the first error in an error response.</summary>
    /// <param name="response">The error response.</param>
    /// <returns>The first error code.</returns>
    internal static string FirstErrorCode(JsonDocument response) =>
        response.RootElement.GetProperty("errors")[0].GetProperty("code").GetString()!;
}
