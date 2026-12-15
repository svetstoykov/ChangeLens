using System.Text.Json.Nodes;
using System.Text.Json;
using ChangeLens.Engine.IntegrationTests.Support;
using Json.Schema;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol;

/// <summary>
///     Verifies the version 1 engine-protocol schemas and shared fixtures.
/// </summary>
public sealed class EngineProtocolContractTests
{
    private static readonly IReadOnlyDictionary<string, JsonSchema> Schemas = LoadSchemas();

    /// <summary>
    ///     Verifies that a shared fixture satisfies its declared protocol schema.
    /// </summary>
    /// <param name="schemaFileName">The schema file used to validate the fixture.</param>
    /// <param name="fixtureFileName">The fixture file relative to the v1 fixtures directory.</param>
    [Theory]
    [InlineData("engine-status.schema.json", "engine-check-status.request.json")]
    [InlineData("engine-status.schema.json", "engine-check-status.result.json")]
    [InlineData("engine-status.schema.json", "ordered-errors.response.json")]
    [InlineData("error-response.schema.json", "ordered-errors.response.json")]
    [InlineData("engine-status.schema.json", "uncorrelated-error.response.json")]
    [InlineData("error-response.schema.json", "uncorrelated-error.response.json")]
    [InlineData("payload-free-result.schema.json", "engine-check-status.result.json")]
    [InlineData("repository-open.schema.json", "repositories-open.request.json")]
    [InlineData("repository-open.schema.json", "repositories-open.branch.result.json")]
    [InlineData("repository-open.schema.json", "repositories-open.detached.result.json")]
    [InlineData("repository-restore-last.schema.json", "repositories-restore-last.request.json")]
    [InlineData("repository-restore-last.schema.json", "repositories-restore-last.none.result.json")]
    [InlineData(
        "repository-restore-last.schema.json",
        "repositories-restore-last.restored.result.json")]
    [InlineData("repository-list-recent.schema.json", "repositories-list-recent.request.json")]
    [InlineData("repository-list-recent.schema.json", "repositories-list-recent.result.json")]
    [InlineData("repository-remove-recent.schema.json", "repositories-remove-recent.request.json")]
    [InlineData("repository-remove-recent.schema.json", "repositories-remove-recent.result.json")]
    [InlineData("preference-color-theme.schema.json", "preferences-get-color-theme.request.json")]
    [InlineData("preference-color-theme.schema.json", "preferences-get-color-theme.result.json")]
    [InlineData("preference-color-theme.schema.json", "preferences-set-color-theme.request.json")]
    [InlineData("preference-color-theme.schema.json", "preferences-set-color-theme.result.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-list-targets.request.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-list-targets.first-page.result.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-list-targets.next-page.request.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-list-targets.empty.result.json")]
    [InlineData("comparison-prepare.schema.json", "comparisons-prepare.request.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-prepare.source.request.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-prepare.source-ready.result.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-prepare.ready.result.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-prepare.empty.result.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-prepare.conflicts.result.json")]
    [InlineData(
        "comparison-check-freshness.schema.json",
        "comparisons-check-freshness.request.json")]
    [InlineData(
        "comparison-check-freshness.schema.json",
        "comparisons-check-freshness.source.request.json")]
    [InlineData(
        "comparison-check-freshness.schema.json",
        "comparisons-check-freshness.current.result.json")]
    [InlineData(
        "comparison-check-freshness.schema.json",
        "comparisons-check-freshness.stale.result.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-check-remote-baseline.request.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-check-remote-baseline.current.result.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-check-remote-baseline.moved.result.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-check-remote-baseline.no-remote.result.json")]
    [InlineData(
        "comparison-refresh-remote-baseline.schema.json",
        "comparisons-refresh-remote-baseline.request.json")]
    [InlineData(
        "comparison-refresh-remote-baseline.schema.json",
        "comparisons-refresh-remote-baseline.result.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-error-target-invalid.response.json")]
    [InlineData(
        "comparison-refresh-remote-baseline.schema.json",
        "comparisons-error-target-invalid.response.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-error-remote-unreachable.response.json")]
    [InlineData(
        "comparison-refresh-remote-baseline.schema.json",
        "comparisons-error-remote-unreachable.response.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-error-remote-authentication-required.response.json")]
    [InlineData(
        "comparison-refresh-remote-baseline.schema.json",
        "comparisons-error-remote-authentication-required.response.json")]
    [InlineData(
        "comparison-check-remote-baseline.schema.json",
        "comparisons-error-remote-timed-out.response.json")]
    [InlineData(
        "comparison-refresh-remote-baseline.schema.json",
        "comparisons-error-remote-timed-out.response.json")]
    [InlineData(
        "comparison-refresh-remote-baseline.schema.json",
        "comparisons-error-no-remote-configured.response.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-error-invalid-target-query.response.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-error-invalid-target-page.response.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-error-targets-changed.response.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-error-target-unavailable.response.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-error-target-invalid.response.json")]
    [InlineData(
        "comparison-check-freshness.schema.json",
        "comparisons-error-target-invalid.response.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-error-unrelated-history.response.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-error-ambiguous-base.response.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-error-changed-during-preparation.response.json")]
    [InlineData(
        "comparison-prepare.schema.json",
        "comparisons-error-too-large.response.json")]
    [InlineData(
        "comparison-list-targets.schema.json",
        "comparisons-error-timed-out.response.json")]
    [InlineData(
        "comparison-check-freshness.schema.json",
        "comparisons-error-inspection-failed.response.json")]
    [InlineData(
        "comparison-check-freshness.schema.json",
        "comparisons-error-invalid-freshness-token.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-invalid-target-query.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-invalid-target-page.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-targets-changed.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-target-unavailable.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-target-invalid.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-unrelated-history.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-ambiguous-base.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-changed-during-preparation.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-too-large.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-timed-out.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-inspection-failed.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-invalid-freshness-token.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-remote-unreachable.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-remote-authentication-required.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-remote-timed-out.response.json")]
    [InlineData(
        "error-response.schema.json",
        "comparisons-error-no-remote-configured.response.json")]
    [InlineData("analysis-start.schema.json", "analysis-start.accepted.result.json")]
    [InlineData("analysis-start.schema.json", "analysis-start.source.request.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.source.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.completed.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.polyglot-tests.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.captured.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.capturing.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.understanding-repository.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.collecting-evidence.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.connecting-evidence.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.assembling-story.result.json")]
    [InlineData("analysis-poll-run.schema.json", "analysis-poll-run.validating-and-publishing.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.completed-with-reading-model.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.structural-partial.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.structural-unsupported.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.structural-not-analyzed.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.structural-truncated-tests.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.completed-with-findings.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.review-clean.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.review-no-defects-confirmed.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.review-failed.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.review-failed-legacy.result.json")]
    [InlineData(
        "analysis-poll-run.schema.json",
        "analysis-poll-run.review-too-large.result.json")]
    [InlineData("analysis-get-active.schema.json", "analysis-get-active.active.result.json")]
    [InlineData("analysis-get-last.schema.json", "analysis-get-last.request.json")]
    [InlineData("analysis-get-last.schema.json", "analysis-get-last.none.result.json")]
    [InlineData("analysis-get-last.schema.json", "analysis-get-last.found.result.json")]
    [InlineData("analysis-list-runs.schema.json", "analysis-list-runs.request.json")]
    [InlineData("analysis-list-runs.schema.json", "analysis-list-runs.result.json")]
    [InlineData("analysis-list-runs.schema.json", "analysis-list-runs.empty.result.json")]
    [InlineData("analysis-list-runs.schema.json", "analysis-error-repository-unavailable.response.json")]
    [InlineData("analysis-delete-run.schema.json", "analysis-delete-run.request.json")]
    [InlineData("analysis-delete-run.schema.json", "analysis-delete-run.result.json")]
    [InlineData("analysis-delete-run.schema.json", "analysis-error-unknown-run.response.json")]
    [InlineData("analysis-delete-run.schema.json", "analysis-error-run-not-finished.response.json")]
    [InlineData("analysis-cancel.schema.json", "analysis-cancel.result.json")]
    [InlineData("analysis-list-changed-files.schema.json", "analysis-list-changed-files.request.json")]
    [InlineData("analysis-list-changed-files.schema.json", "analysis-list-changed-files.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.request.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.available-after.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.available-before.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.redacted.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.exceeded-analysis-limit.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.unchanged-context.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.absent.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.withheld.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.binary.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.too-large.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-get-file-content.unavailable.result.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-error-file-not-in-run.response.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-error-run-not-completed.response.json")]
    [InlineData("analysis-get-file-content.schema.json", "analysis-error-unknown-run.response.json")]
    [InlineData("analysis-list-changed-files.schema.json", "analysis-error-run-not-completed.response.json")]
    [InlineData("analysis-list-changed-files.schema.json", "analysis-error-unknown-run.response.json")]
    [InlineData("analysis-start.schema.json", "analysis-start.provider-revision.request.json")]
    [InlineData("analysis-start.schema.json", "analysis-start.source.provider-revision.request.json")]
    [InlineData("error-response.schema.json", "analysis-error-provider-not-configured.response.json")]
    [InlineData("error-response.schema.json", "analysis-error-provider-stale-revision.response.json")]
    [InlineData("error-response.schema.json", "analysis-error-provider-storage-failed.response.json")]
    [InlineData("error-response.schema.json", "analysis-error-provider-unreadable.response.json")]
    [InlineData("analysis-start.schema.json", "analysis-error-provider-not-configured.response.json")]
    [InlineData("analysis-start.schema.json", "analysis-error-provider-stale-revision.response.json")]
    [InlineData("analysis-start.schema.json", "analysis-error-provider-storage-failed.response.json")]
    [InlineData("analysis-start.schema.json", "analysis-error-provider-unreadable.response.json")]
    [InlineData("provider-settings-get.schema.json", "provider-settings-get.request.json")]
    [InlineData("provider-settings-get.schema.json", "provider-settings-get.absent.result.json")]
    [InlineData("provider-settings-get.schema.json", "provider-settings-get.configured-hosted.result.json")]
    [InlineData("provider-settings-get.schema.json", "provider-settings-get.configured-local.result.json")]
    [InlineData("provider-settings-get.schema.json", "provider-settings-get.unreadable.result.json")]
    [InlineData("provider-settings-get.schema.json", "provider-settings-get.storage-failed.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-get.storage-failed.response.json")]
    [InlineData("provider-settings-models.schema.json", "provider-settings-models.request.json")]
    [InlineData("provider-settings-models.schema.json", "provider-settings-models.hosted.request.json")]
    [InlineData("provider-settings-models.schema.json", "provider-settings-models.hosted.result.json")]
    [InlineData("provider-settings-models.schema.json", "provider-settings-models.local.result.json")]
    [InlineData("provider-settings-remove.schema.json", "provider-settings-remove.request.json")]
    [InlineData("provider-settings-remove.schema.json", "provider-settings-remove.result.json")]
    [InlineData("provider-settings-test-and-save.schema.json", "provider-settings-test-and-save.local.request.json")]
    [InlineData("provider-settings-test-and-save.schema.json", "provider-settings-test-and-save.local.result.json")]
    [InlineData("provider-settings-test-and-save.schema.json", "provider-settings-test-and-save.hosted.request.json")]
    [InlineData("provider-settings-test-and-save.schema.json", "provider-settings-test-and-save.hosted.result.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-busy.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-invalid-profile.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-stale-revision.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-test-bad-credentials.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-test-invalid-response.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-test-model-unavailable.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-test-rate-limited.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-test-request-failed.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-test-timed-out.response.json")]
    [InlineData("error-response.schema.json", "provider-settings-error-test-unreachable.response.json")]
    public void SharedFixtureMatchesSchema(string schemaFileName, string fixtureFileName)
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(FixturePath(fixtureFileName)));

        var result = Schemas[schemaFileName].Evaluate(fixture.RootElement);

        Assert.True(result.IsValid);
    }

    /// <summary>
    ///     Verifies the poll-result schema requires the change-context flag and rejects a non-boolean one.
    /// </summary>
    [Fact]
    public void PollResultSchemaRequiresBooleanChangeContextProvided()
    {
        var fixture = File.ReadAllText(FixturePath("analysis-poll-run.completed.result.json"));
        var missing = JsonNode.Parse(fixture)!;
        missing["result"]!.AsObject().Remove("changeContextProvided");
        var notBoolean = JsonNode.Parse(fixture)!;
        notBoolean["result"]!["changeContextProvided"] = "yes";

        foreach (var document in new[] { missing, notBoolean })
        {
            using var instance = JsonDocument.Parse(document.ToJsonString());
            Assert.False(Schemas["analysis-poll-run.schema.json"].Evaluate(instance.RootElement).IsValid);
        }
    }

    /// <summary>
    ///     Verifies that a non-GUID snapshot identifier fails poll-result schema validation.
    /// </summary>
    [Fact]
    public void PollResultSchemaRejectsNonGuidSnapshotIdentifier()
    {
        var malformed = File.ReadAllText(FixturePath("analysis-poll-run.captured.result.json"))
            .Replace("\"snapshotId\":\"7198a1b2-3c4d-4e5f-8a9b-0123456789ab\"", "\"snapshotId\":\"snapshot-1\"",
                StringComparison.Ordinal);
        using var instance = JsonDocument.Parse(malformed);

        var result = Schemas["analysis-poll-run.schema.json"].Evaluate(instance.RootElement);

        Assert.False(result.IsValid);
    }

    /// <summary>
    ///     Verifies the poll-result schema rejects an unapproved area shape and a missing reading model.
    /// </summary>
    [Fact]
    public void PollResultSchemaRejectsUnapprovedShapeAndMissingReadingModel()
    {
        var fixture = File.ReadAllText(FixturePath("analysis-poll-run.completed-with-reading-model.result.json"));
        var unapprovedShape = fixture.Replace("\"shape\":\"walk\"", "\"shape\":\"spiral\"", StringComparison.Ordinal);
        using var shapeInstance = JsonDocument.Parse(unapprovedShape);

        Assert.False(Schemas["analysis-poll-run.schema.json"].Evaluate(shapeInstance.RootElement).IsValid);

        var withoutReadingModel = JsonNode.Parse(fixture)!;
        withoutReadingModel["result"]!.AsObject().Remove("readingModel");
        using var missingInstance = JsonDocument.Parse(withoutReadingModel.ToJsonString());

        Assert.False(Schemas["analysis-poll-run.schema.json"].Evaluate(missingInstance.RootElement).IsValid);

        var withoutStructural = JsonNode.Parse(fixture)!;
        withoutStructural["result"]!["readingModel"]!.AsObject().Remove("structural");
        using var missingStructuralInstance = JsonDocument.Parse(withoutStructural.ToJsonString());

        Assert.False(Schemas["analysis-poll-run.schema.json"].Evaluate(missingStructuralInstance.RootElement).IsValid);

        var unknownStructuralStatus = JsonNode.Parse(fixture)!;
        unknownStructuralStatus["result"]!["readingModel"]!["structural"]!["status"] = "guessed";
        using var unknownStatusInstance = JsonDocument.Parse(unknownStructuralStatus.ToJsonString());

        Assert.False(Schemas["analysis-poll-run.schema.json"].Evaluate(unknownStatusInstance.RootElement).IsValid);
    }

    /// <summary>
    ///     Verifies the poll-result schema rejects a reading model missing findings or review, an unapproved severity,
    ///     more than ten findings, and a review whose recommendation or withheld count contradicts its status.
    /// </summary>
    [Fact]
    public void PollResultSchemaRejectsMalformedFindingsAndReview()
    {
        var fixture = File.ReadAllText(FixturePath("analysis-poll-run.completed-with-findings.result.json"));
        Action<JsonObject>[] mutations =
        [
            readingModel => readingModel.Remove("findings"),
            readingModel => readingModel.Remove("review"),
            readingModel => readingModel["findings"]![0]!["severity"] = "question",
            readingModel => readingModel["findings"]![0]!["areaId"] = "",
            readingModel => readingModel["findings"] = new JsonArray(Enumerable.Range(0, 11)
                .Select(_ => readingModel["findings"]![0]!.DeepClone()).ToArray()),
            readingModel => readingModel["review"]!["recommendation"] = null,
            readingModel => readingModel["review"] = JsonNode.Parse(
                """{"status":"failed","recommendation":"noDefectsFound","withheldCount":0,"failureReason":"timeout"}"""),
            readingModel => readingModel["review"] = JsonNode.Parse(
                """{"status":"tooLarge","recommendation":null,"withheldCount":1,"failureReason":null}"""),
            readingModel => readingModel["review"]!["failureReason"] = "timeout",
            readingModel => readingModel["review"]!.AsObject().Remove("failureReason"),
            readingModel => readingModel["review"] = JsonNode.Parse(
                """{"status":"failed","recommendation":null,"withheldCount":0,"failureReason":"unknown"}"""),
            readingModel => readingModel["review"] = JsonNode.Parse(
                """{"status":"notRun","recommendation":null,"withheldCount":0,"failureReason":"outputLimit"}"""),
        ];

        foreach (var mutation in mutations)
        {
            var document = JsonNode.Parse(fixture)!;
            mutation(document["result"]!["readingModel"]!.AsObject());
            using var instance = JsonDocument.Parse(document.ToJsonString());

            Assert.False(Schemas["analysis-poll-run.schema.json"].Evaluate(instance.RootElement).IsValid);
        }
    }

    /// <summary>
    ///     Verifies that inputless actions accept ignored parameters.
    /// </summary>
    /// <param name="schemaFileName">The schema used to validate the request.</param>
    /// <param name="json">The inputless action request with an ignored parameters value.</param>
    [Theory]
    [InlineData(
        "engine-status.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"engine.checkStatus","parameters":{"ignored":true}}""")]
    [InlineData(
        "repository-restore-last.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"repositories.restoreLast","parameters":null}""")]
    [InlineData(
        "repository-list-recent.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"repositories.listRecent","parameters":[]}""")]
    [InlineData(
        "preference-color-theme.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"preferences.getColorTheme","parameters":"ignored"}""")]
    public void InputlessActionSchemasAcceptIgnoredParameters(string schemaFileName, string json)
    {
        using var instance = JsonDocument.Parse(json);

        var result = Schemas[schemaFileName].Evaluate(instance.RootElement);

        Assert.True(result.IsValid);
    }

    /// <summary>
    ///     Verifies that the shared error schema rejects empty and malformed error collections.
    /// </summary>
    /// <param name="json">The invalid error response.</param>
    [Theory]
    [InlineData("""{"protocolVersion":1,"type":"error","requestId":"desktop-43","errors":[]}""")]
    [InlineData("""{"protocolVersion":1,"type":"error","requestId":"desktop-43","errors":[{"type":"Validation","code":"","message":"Bad"}]}""")]
    [InlineData("""{"protocolVersion":1,"type":"error","requestId":"desktop-43","errors":[{"type":"Unknown","code":"fixture.first","message":"Bad"}]}""")]
    public void ErrorSchemaRejectsInvalidCollections(string json)
    {
        using var instance = JsonDocument.Parse(json);

        var result = Schemas["error-response.schema.json"].Evaluate(instance.RootElement);

        Assert.False(result.IsValid);
    }

    /// <summary>
    ///     Verifies that protocol schemas reject identifiers and error text containing only whitespace.
    /// </summary>
    /// <param name="schemaFileName">The schema used to validate the document.</param>
    /// <param name="json">The document containing a whitespace-only string.</param>
    [Theory]
    [InlineData(
        "engine-status.schema.json",
        """{"protocolVersion":1,"requestId":" \t ","action":"engine.checkStatus"}""")]
    [InlineData(
        "payload-free-result.schema.json",
        """{"protocolVersion":1,"type":"result","requestId":" \t ","result":null}""")]
    [InlineData(
        "error-response.schema.json",
        """{"protocolVersion":1,"type":"error","requestId":" \t ","errors":[{"type":"Validation","code":"fixture.first","message":"Bad"}]}""")]
    [InlineData(
        "error-response.schema.json",
        """{"protocolVersion":1,"type":"error","requestId":"desktop-43","errors":[{"type":"Validation","code":" \t ","message":"Bad"}]}""")]
    [InlineData(
        "error-response.schema.json",
        """{"protocolVersion":1,"type":"error","requestId":"desktop-43","errors":[{"type":"Validation","code":"fixture.first","message":" \t "}]}""")]
    public void SchemasRejectWhitespaceOnlyStrings(string schemaFileName, string json)
    {
        using var instance = JsonDocument.Parse(json);

        var result = Schemas[schemaFileName].Evaluate(instance.RootElement);

        Assert.False(result.IsValid);
    }

    /// <summary>
    ///     Verifies that the repository-open schema rejects malformed requests and results.
    /// </summary>
    /// <param name="json">The malformed repository-open message.</param>
    [Theory]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"repositories.open"}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"repositories.open","parameters":{}}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"repositories.open","parameters":{"path":1}}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"repositories.open","parameters":{"path":" "}}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"repositories.open","parameters":{"path":"/repo","extra":true}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"branch","revision":"0123456789abcdef0123456789abcdef01234567"}}}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"detached","name":"main","revision":"0123456789abcdef0123456789abcdef01234567"}}}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"detached","revision":"0123456789ABCDEF0123456789ABCDEF01234567"}}}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"detached","revision":"0123456789abcdef"}}}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":" ","canonicalPath":"/repo","head":{"kind":"branch","name":"main","revision":"0123456789abcdef0123456789abcdef01234567"}}}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":" ","head":{"kind":"branch","name":"main","revision":"0123456789abcdef0123456789abcdef01234567"}}}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"branch","name":" ","revision":"0123456789abcdef0123456789abcdef01234567"}}}}""")]
    public void RepositoryOpenSchemaRejectsMalformedMessages(string json)
    {
        using var instance = JsonDocument.Parse(json);

        var result = Schemas["repository-open.schema.json"].Evaluate(instance.RootElement);

        Assert.False(result.IsValid);
    }

    /// <summary>
    ///     Verifies that duplicate repository-open path properties are rejected before schema evaluation.
    /// </summary>
    [Fact]
    public void RepositoryOpenContractRejectsDuplicatePathProperties()
    {
        const string request =
            """{"protocolVersion":1,"requestId":"id","action":"repositories.open","parameters":{"path":"/first","path":"/second"}}""";

        Assert.False(IsContractValid("repository-open.schema.json", request));
    }

    /// <summary>
    ///     Verifies the target-list contract rejects malformed requests and result fields.
    /// </summary>
    /// <param name="json">The malformed target-list exchange.</param>
    [Theory]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets"}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":null}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":{}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listtargets","parameters":{"path":"/repo"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":{"Path":"/repo"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":{"path":"/repo","query":null}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":{"path":"/repo","after":"refs/heads/main"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":{"path":"/repo","targetSetToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":{"path":"/repo","after":"refs/heads/main","targetSetToken":"ABCDEF6789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"targets":[{"kind":"REMOTE_TRACKING","name":"origin/main","fullName":"refs/remotes/origin/main","revision":"0123456789abcdef0123456789abcdef01234567"}],"suggestedTarget":null,"nextCursor":null,"targetSetToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","unsupportedTargetCount":0}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"targets":[],"suggestedTarget":null,"nextCursor":null,"targetSetToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","unsupportedTargetCount":-1}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"targets":[],"suggestedTarget":null,"nextCursor":null,"targetSetToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","unsupportedTargetCount":0.5}}""")]
    public void ComparisonListTargetsSchemaRejectsMalformedMessages(string json)
    {
        Assert.False(IsContractValid("comparison-list-targets.schema.json", json));
    }

    /// <summary>
    ///     Verifies target-list scalar bounds and duplicate-property rejection.
    /// </summary>
    [Fact]
    public void ComparisonListTargetsSchemaRejectsOverlongAndDuplicateFields()
    {
        var token = new string('0', 64);

        Assert.False(
            IsContractValid(
                "comparison-list-targets.schema.json",
                JsonSerializer.Serialize(
                    new
                    {
                        protocolVersion = 1,
                        requestId = "id",
                        action = "comparisons.listTargets",
                        parameters = new { path = "/repo", query = new string('q', 257) },
                    })));
        Assert.False(
            IsContractValid(
                "comparison-list-targets.schema.json",
                JsonSerializer.Serialize(
                    new
                    {
                        protocolVersion = 1,
                        requestId = "id",
                        action = "comparisons.listTargets",
                        parameters = new
                        {
                            path = "/repo",
                            after = "refs/heads/" + new string('c', 4_086),
                            targetSetToken = token,
                        },
                    })));
        Assert.False(
            IsContractValid(
                "comparison-list-targets.schema.json",
                """{"protocolVersion":1,"requestId":"id","action":"comparisons.listTargets","parameters":{"path":"/first","path":"/second"}}"""));
    }

    /// <summary>
    ///     Verifies the comparison-preparation contract rejects malformed requests, counts, revisions, and unions.
    /// </summary>
    /// <param name="json">The malformed comparison-preparation exchange.</param>
    [Theory]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.prepare","parameters":{"path":"/repo"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.prepare","parameters":{"path":"/repo","target":null}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.Prepare","parameters":{"path":"/repo","target":"refs/heads/main"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.prepare","parameters":{"path":"/repo","target":"refs/heads/main","extra":true}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"branch","name":"main","revision":"0123456789abcdef0123456789abcdef01234567"}},"target":{"kind":"local","name":"topic","fullName":"refs/heads/topic","revision":"bad"},"mergeBaseRevision":"0123456789abcdef0123456789abcdef01234567","currentWorkCommitCount":1,"targetOnlyCommitCount":0,"changedFileTotal":1,"uncommittedFileTotal":0,"stagedFileCount":0,"unstagedFileCount":0,"untrackedFileCount":0,"readiness":{"state":"ready"},"freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"branch","name":"main","revision":"0123456789abcdef0123456789abcdef01234567"}},"target":{"kind":"local","name":"topic","fullName":"refs/heads/topic","revision":"0123456789abcdef0123456789abcdef01234567"},"mergeBaseRevision":"0123456789abcdef0123456789abcdef01234567","currentWorkCommitCount":-1,"targetOnlyCommitCount":0,"changedFileTotal":1,"uncommittedFileTotal":0,"stagedFileCount":0,"unstagedFileCount":0,"untrackedFileCount":0,"readiness":{"state":"ready","conflictedFileCount":0},"freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"branch","name":"main","revision":"0123456789abcdef0123456789abcdef01234567"}},"target":{"kind":"local","name":"topic","fullName":"refs/heads/topic","revision":"0123456789abcdef0123456789abcdef01234567"},"mergeBaseRevision":"0123456789abcdef0123456789abcdef01234567","currentWorkCommitCount":1.5,"targetOnlyCommitCount":0,"changedFileTotal":1,"uncommittedFileTotal":0,"stagedFileCount":0,"unstagedFileCount":0,"untrackedFileCount":0,"readiness":{"state":"unknown"},"freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    public void ComparisonPrepareSchemaRejectsMalformedMessages(string json)
    {
        Assert.False(IsContractValid("comparison-prepare.schema.json", json));
    }

    /// <summary>
    ///     Verifies preparation rejects an overlong target and duplicate target property.
    /// </summary>
    [Fact]
    public void ComparisonPrepareSchemaRejectsOverlongAndDuplicateTargets()
    {
        Assert.False(
            IsContractValid(
                "comparison-prepare.schema.json",
                JsonSerializer.Serialize(
                    new
                    {
                        protocolVersion = 1,
                        requestId = "id",
                        action = "comparisons.prepare",
                        parameters = new
                        {
                            path = "/repo",
                            target = "refs/heads/" + new string('t', 4_086),
                        },
                    })));
        Assert.False(
            IsContractValid(
                "comparison-prepare.schema.json",
                """{"protocolVersion":1,"requestId":"id","action":"comparisons.prepare","parameters":{"path":"/repo","target":"refs/heads/one","target":"refs/heads/two"}}"""));
    }

    /// <summary>
    ///     Verifies preparation rejects a malformed, null, duplicate, or unapproved source reference.
    /// </summary>
    /// <param name="json">The malformed comparison-preparation exchange.</param>
    [Theory]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.prepare","parameters":{"path":"/repo","target":"refs/heads/main","source":"topic"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.prepare","parameters":{"path":"/repo","target":"refs/heads/main","source":null}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.prepare","parameters":{"path":"/repo","target":"refs/heads/main","source":"refs/heads/one","source":"refs/heads/two"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"repository":{"name":"repo","canonicalPath":"/repo","head":{"kind":"branch","name":"main","revision":"0123456789abcdef0123456789abcdef01234567"}},"target":{"kind":"local","name":"topic","fullName":"refs/heads/topic","revision":"0123456789abcdef0123456789abcdef01234567"},"source":{"kind":"local","name":"feature","fullName":"refs/tags/feature","revision":"0123456789abcdef0123456789abcdef01234567"},"mergeBaseRevision":"0123456789abcdef0123456789abcdef01234567","currentWorkCommitCount":1,"targetOnlyCommitCount":0,"changedFileTotal":1,"uncommittedFileTotal":0,"stagedFileCount":0,"unstagedFileCount":0,"untrackedFileCount":0,"readiness":{"state":"ready"},"freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    public void ComparisonPrepareSchemaRejectsMalformedSource(string json)
    {
        Assert.False(IsContractValid("comparison-prepare.schema.json", json));
    }

    /// <summary>
    ///     Verifies the freshness contract rejects malformed requests, tokens, tags, and union fields.
    /// </summary>
    /// <param name="json">The malformed freshness exchange.</param>
    [Theory]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkFreshness","parameters":{"path":"/repo","target":"refs/heads/main"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkFreshness","parameters":{"path":"/repo","target":"refs/heads/main","freshnessToken":null}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkfreshness","parameters":{"path":"/repo","target":"refs/heads/main","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkFreshness","parameters":{"path":"/repo","target":"refs/heads/main","freshnessToken":"ABCDEF6789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"CURRENT"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"current","extra":true}}""")]
    public void ComparisonCheckFreshnessSchemaRejectsMalformedMessages(string json)
    {
        Assert.False(IsContractValid("comparison-check-freshness.schema.json", json));
    }

    /// <summary>
    ///     Verifies the freshness contract rejects a malformed, null, or duplicate source reference.
    /// </summary>
    /// <param name="json">The malformed freshness exchange.</param>
    [Theory]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkFreshness","parameters":{"path":"/repo","target":"refs/heads/main","source":"main","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkFreshness","parameters":{"path":"/repo","target":"refs/heads/main","source":null,"freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkFreshness","parameters":{"path":"/repo","target":"refs/heads/main","source":"refs/heads/one","source":"refs/remotes/origin/one","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    public void ComparisonCheckFreshnessSchemaRejectsMalformedSource(string json)
    {
        Assert.False(IsContractValid("comparison-check-freshness.schema.json", json));
    }

    /// <summary>
    ///     Verifies the remote-baseline-check contract rejects malformed requests and result fields.
    /// </summary>
    /// <param name="json">The malformed remote-baseline-check exchange.</param>
    [Theory]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkRemoteBaseline","parameters":{"path":"/repo"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkRemoteBaseline","parameters":{"path":"/repo","target":"refs/heads/main"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.checkremotebaseline","parameters":{"path":"/repo","target":"refs/remotes/origin/main"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"CURRENT","remoteRevision":"0123456789abcdef0123456789abcdef01234567"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"current"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"noRemote","remoteRevision":"0123456789abcdef0123456789abcdef01234567"}}""")]
    public void ComparisonCheckRemoteBaselineSchemaRejectsMalformedMessages(string json)
    {
        Assert.False(IsContractValid("comparison-check-remote-baseline.schema.json", json));
    }

    /// <summary>
    ///     Verifies the remote-baseline-refresh contract rejects malformed requests and result fields.
    /// </summary>
    /// <param name="json">The malformed remote-baseline-refresh exchange.</param>
    [Theory]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.refreshRemoteBaseline","parameters":{"path":"/repo"}}""")]
    [InlineData(
        """{"protocolVersion":1,"requestId":"id","action":"comparisons.refreshRemoteBaseline","parameters":{"path":"/repo","target":"refs/heads/main"}}""")]
    [InlineData(
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"remoteRevision":"bad"}}""")]
    public void ComparisonRefreshRemoteBaselineSchemaRejectsMalformedMessages(string json)
    {
        Assert.False(IsContractValid("comparison-refresh-remote-baseline.schema.json", json));
    }

    /// <summary>Verifies analysis-start transport structure and identifier bounds.</summary>
    [Theory]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"analysis.start","parameters":{"path":"/repo","target":"refs/heads/main"}}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"analysis.start","parameters":{"path":"/repo","target":"refs/heads/main","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","checks":{"build":true,"tests":false}}}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"analysis.start","parameters":{"path":"/repo","path":"/repo","target":"refs/heads/main","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    public void AnalysisStartSchemaRejectsMalformedMessages(string json)
    {
        Assert.False(IsContractValid("analysis-start.schema.json", json));
    }

    /// <summary>Verifies analysis-start rejects malformed, null, and duplicate source references.</summary>
    [Theory]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"analysis.start","parameters":{"path":"/repo","target":"refs/heads/main","source":"feature","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"analysis.start","parameters":{"path":"/repo","target":"refs/heads/main","source":null,"freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"analysis.start","parameters":{"path":"/repo","target":"refs/heads/main","source":"refs/heads/one","source":"refs/remotes/origin/one","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"}}""")]
    public void AnalysisStartSchemaRejectsMalformedSource(string json)
    {
        Assert.False(IsContractValid("analysis-start.schema.json", json));
    }

    /// <summary>Verifies analysis-poll-run rejects invalid terminal counts and run identifiers.</summary>
    [Theory]
    [InlineData("""{"protocolVersion":1,"requestId":"id","action":"analysis.pollRun","parameters":{"runId":"not-a-guid"}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","state":"completedWithLimitations","repository":{"repositoryId":"5298a1b2-3c4d-4e5f-8a9b-0123456789ab","displayName":"repo","canonicalPath":"/repo","head":"0123456789abcdef0123456789abcdef01234567"},"comparison":{"target":"refs/heads/main","targetRevision":"89abcdef0123456789abcdef0123456789abcdef","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"},"requestedAt":1,"captureStartedAt":null,"capturedAt":null,"snapshotId":null,"cancellationRequested":false,"changeContextProvided":false,"facts":[],"terminal":{"kind":"completedWithLimitations","terminalAt":2,"limitationCount":-1},"interruptedAt":null,"interruptionReason":null}}""")]
    public void AnalysisPollRunSchemaRejectsMalformedMessages(string json)
    {
        Assert.False(IsContractValid("analysis-poll-run.schema.json", json));
    }

    /// <summary>Verifies analysis-poll-run rejects a malformed or duplicate comparison source.</summary>
    [Theory]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","state":"completed","repository":{"repositoryId":"5298a1b2-3c4d-4e5f-8a9b-0123456789ab","displayName":"repo","canonicalPath":"/repo","head":"0123456789abcdef0123456789abcdef01234567"},"comparison":{"target":"refs/heads/main","targetRevision":"89abcdef0123456789abcdef0123456789abcdef","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","source":"feature"},"requestedAt":1,"captureStartedAt":null,"capturedAt":null,"snapshotId":null,"cancellationRequested":false,"changeContextProvided":false,"facts":[],"terminal":{"kind":"completed","terminalAt":2},"interruptedAt":null,"interruptionReason":null}}""")]
    [InlineData("""{"protocolVersion":1,"type":"result","requestId":"id","result":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","state":"completed","repository":{"repositoryId":"5298a1b2-3c4d-4e5f-8a9b-0123456789ab","displayName":"repo","canonicalPath":"/repo","head":"0123456789abcdef0123456789abcdef01234567"},"comparison":{"target":"refs/heads/main","targetRevision":"89abcdef0123456789abcdef0123456789abcdef","freshnessToken":"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef","source":"refs/heads/one","source":"refs/remotes/origin/one"},"requestedAt":1,"captureStartedAt":null,"capturedAt":null,"snapshotId":null,"cancellationRequested":false,"changeContextProvided":false,"facts":[],"terminal":{"kind":"completed","terminalAt":2},"interruptedAt":null,"interruptionReason":null}}""")]
    public void AnalysisPollRunSchemaRejectsMalformedSource(string json)
    {
        Assert.False(IsContractValid("analysis-poll-run.schema.json", json));
    }

    /// <summary>Verifies the analysis-history schemas reject malformed requests and results.</summary>
    /// <param name="schemaFileName">The schema used to validate the document.</param>
    /// <param name="json">The malformed analysis-history message.</param>
    [Theory]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.listRuns"}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.listRuns","parameters":{"path":""}}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.listRuns","parameters":{"path":"/repo","extra":true}}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.listRuns","parameters":{"path":"/one","path":"/two"}}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"runs":[{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","requestedAt":1,"terminalAt":2,"state":"completed","target":"refs/heads/main","freshness":"current"}]}}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"runs":[{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","requestedAt":1,"terminalAt":2,"state":"completed","target":"refs/heads/main","findingCounts":{"critical":-1,"warning":0,"question":0},"excludedUncommittedTotal":0,"freshness":"current"}]}}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"runs":[{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","requestedAt":1,"terminalAt":2,"state":"pendingCapture","target":"refs/heads/main","excludedUncommittedTotal":0,"freshness":"current"}]}}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"runs":[{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","requestedAt":1,"terminalAt":2,"state":"completed","target":"refs/heads/main","excludedUncommittedTotal":0,"freshness":"expired"}]}}""")]
    [InlineData("analysis-list-runs.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"runs":[{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","requestedAt":1,"terminalAt":2,"state":"completed","target":"refs/heads/main","excludedUncommittedTotal":-1,"freshness":"current"}]}}""")]
    [InlineData("analysis-delete-run.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.deleteRun"}""")]
    [InlineData("analysis-delete-run.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.deleteRun","parameters":{}}""")]
    [InlineData("analysis-delete-run.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.deleteRun","parameters":{"runId":"not-a-guid"}}""")]
    [InlineData("analysis-delete-run.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.deleteRun","parameters":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","extra":true}}""")]
    [InlineData("analysis-delete-run.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"unknown"}}""")]
    public void AnalysisHistorySchemasRejectMalformedMessages(string schemaFileName, string json)
    {
        Assert.False(IsContractValid(schemaFileName, json));
    }

    /// <summary>Verifies the changed-file list fixture contains every changed-file kind.</summary>
    [Fact]
    public void ListChangedFilesFixtureIncludesEveryKind()
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(FixturePath("analysis-list-changed-files.result.json")));
        var kinds = fixture.RootElement
            .GetProperty("result")
            .GetProperty("files")
            .EnumerateArray()
            .Select(file => file.GetProperty("kind").GetString())
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("code", kinds);
        Assert.Contains("test", kinds);
        Assert.Contains("benchmark", kinds);
    }

    /// <summary>Verifies the file-access schemas reject malformed requests and results.</summary>
    [Theory]
    [InlineData("analysis-list-changed-files.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.listChangedFiles","parameters":{"runId":"not-a-guid"}}""")]
    [InlineData("analysis-list-changed-files.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.listChangedFiles","parameters":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","extra":1}}""")]
    [InlineData("analysis-list-changed-files.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"files":[{"path":"a","previousPath":null,"status":"unchanged","withheld":false,"kind":"code"}]}}""")]
    [InlineData("analysis-list-changed-files.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"files":[{"path":"a","previousPath":null,"status":"added","kind":"code"}]}}""")]
    [InlineData("analysis-list-changed-files.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"files":[{"path":"a","previousPath":null,"status":"added","withheld":false}]}}""")]
    [InlineData("analysis-list-changed-files.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"files":[{"path":"a","previousPath":null,"status":"added","withheld":false,"kind":"other"}]}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.getFileContent","parameters":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","path":"a"}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.getFileContent","parameters":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","path":"a","side":"both"}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"requestId":"id","action":"analysis.getFileContent","parameters":{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","path":"","side":"after"}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"path":"a","previousPath":null,"status":"added","side":"after","state":"available","text":null,"redactedLineCount":0,"changedLines":[],"exceededAnalysisBlobLimit":false}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"path":"a","previousPath":null,"status":"added","side":"before","state":"absent","text":"x","redactedLineCount":0,"changedLines":null,"exceededAnalysisBlobLimit":false}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"path":"a","previousPath":null,"status":"added","side":"before","state":"available","text":"x","redactedLineCount":0,"changedLines":[],"exceededAnalysisBlobLimit":false}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"path":"a","previousPath":null,"status":"added","side":"after","state":"available","text":"x","redactedLineCount":0,"changedLines":null,"exceededAnalysisBlobLimit":false}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"path":"a","previousPath":null,"status":"added","side":"after","state":"available","text":"x","redactedLineCount":0,"changedLines":[{"startLine":0,"endLine":1}],"exceededAnalysisBlobLimit":false}}""")]
    [InlineData("analysis-get-file-content.schema.json", """{"protocolVersion":1,"type":"result","requestId":"id","result":{"path":"a","previousPath":null,"status":"added","side":"after","state":"mystery","text":null,"redactedLineCount":0,"changedLines":null,"exceededAnalysisBlobLimit":false}}""")]
    public void FileAccessSchemasRejectMalformedMessages(string schemaFileName, string json)
    {
        Assert.False(IsContractValid(schemaFileName, json));
    }

    /// <summary>Verifies provider settings schemas reject malformed, incomplete, and mistyped exchanges.</summary>
    /// <param name="schemaFileName">The schema used to validate the document.</param>
    /// <param name="json">The malformed provider settings message.</param>
    [Theory]
    [InlineData(
        "provider-settings-get.schema.json",
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"configured","profile":{"revision":"rev-1","provider":"deepseek","connection":"apiKey","model":"deepseek-chat","contextWindowTokens":128000,"maxOutputTokens":8192,"keySaved":true,"destination":"https://api.deepseek.com/v1","apiKey":"sk-test-SENTINEL-0007"}}}""")]
    [InlineData(
        "provider-settings-get.schema.json",
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"configured"}}""")]
    [InlineData(
        "provider-settings-get.schema.json",
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"state":"unreadable","recoveryRevision":"not-a-sha"}}""")]
    [InlineData(
        "provider-settings-models.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.models"}""")]
    [InlineData(
        "provider-settings-models.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.models","parameters":{"provider":"unknown"}}""")]
    [InlineData(
        "provider-settings-models.schema.json",
        """{"protocolVersion":1,"type":"result","requestId":"id","result":{"models":[{"id":"m","displayName":"M","contextWindowTokens":1}],"manualEntryAllowed":true}}""")]
    [InlineData(
        "provider-settings-remove.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.remove","parameters":{}}""")]
    [InlineData(
        "provider-settings-remove.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.remove","parameters":{"expectedRevision":null}}""")]
    [InlineData(
        "provider-settings-test-and-save.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.testAndSave","parameters":{"expectedRevision":null,"proposedRevision":"rev-deepseek-9876543210","provider":"deepseek","connection":"apiKey","model":"deepseek-chat","contextWindowTokens":128000,"maxOutputTokens":8192}}""")]
    [InlineData(
        "provider-settings-test-and-save.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.testAndSave","parameters":{"expectedRevision":null,"proposedRevision":"rev-local-0123456789","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":128000,"maxOutputTokens":8192,"port":11434,"key":{"mode":"reuse"}}}""")]
    [InlineData(
        "provider-settings-test-and-save.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.testAndSave","parameters":{"expectedRevision":null,"proposedRevision":"short","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":128000,"maxOutputTokens":8192,"port":11434}}""")]
    [InlineData(
        "provider-settings-test-and-save.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.testAndSave","parameters":{"expectedRevision":null,"proposedRevision":"rev-local-0123456789","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":"many","maxOutputTokens":8192,"port":11434}}""")]
    [InlineData(
        "provider-settings-test-and-save.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.testAndSave","parameters":{"expectedRevision":null,"proposedRevision":"rev-local-0123456789","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":128000,"maxOutputTokens":8192,"port":11434,"unexpected":true}}""")]
    [InlineData(
        "provider-settings-test-and-save.schema.json",
        """{"protocolVersion":1,"requestId":"id","action":"providerSettings.testAndSave","parameters":{"expectedRevision":null,"expectedRevision":null,"proposedRevision":"rev-local-0123456789","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":128000,"maxOutputTokens":8192,"port":11434}}""")]
    public void ProviderSettingsSchemasRejectMalformedMessages(string schemaFileName, string json)
    {
        Assert.False(IsContractValid(schemaFileName, json));
    }

    private static IReadOnlyDictionary<string, JsonSchema> LoadSchemas()
    {
        var names = new[]
        {
            "engine-status.schema.json",
            "error-response.schema.json",
            "payload-free-result.schema.json",
            "repository-open.schema.json",
            "repository-restore-last.schema.json",
            "repository-list-recent.schema.json",
            "repository-remove-recent.schema.json",
            "preference-color-theme.schema.json",
            "comparison-list-targets.schema.json",
            "comparison-prepare.schema.json",
            "comparison-check-freshness.schema.json",
            "comparison-check-remote-baseline.schema.json",
            "comparison-refresh-remote-baseline.schema.json",
            "analysis-start.schema.json",
            "analysis-poll-run.schema.json",
            "analysis-get-active.schema.json",
            "analysis-get-last.schema.json",
            "analysis-list-runs.schema.json",
            "analysis-delete-run.schema.json",
            "analysis-cancel.schema.json",
            "analysis-list-changed-files.schema.json",
            "analysis-get-file-content.schema.json",
            "provider-settings-get.schema.json",
            "provider-settings-models.schema.json",
            "provider-settings-remove.schema.json",
            "provider-settings-test-and-save.schema.json",
        };

        return names.ToDictionary(
            name => name,
            name => JsonSchema.FromFile(Path.Combine(RepositoryPaths.EngineProtocolV1, name)),
            StringComparer.Ordinal);
    }

    /// <summary>
    ///     Determines whether raw JSON satisfies a protocol schema after duplicate-property validation.
    /// </summary>
    /// <param name="schemaFileName">The schema used to validate the JSON.</param>
    /// <param name="json">The raw JSON to validate.</param>
    /// <returns>
    ///     <see langword="true" /> if the JSON has no duplicate properties and satisfies the schema; otherwise,
    ///     <see langword="false" />.
    /// </returns>
    private static bool IsContractValid(string schemaFileName, string json)
    {
        using var instance = JsonDocument.Parse(json);

        return !ContainsDuplicateProperties(instance.RootElement) &&
               Schemas[schemaFileName].Evaluate(instance.RootElement).IsValid;
    }

    /// <summary>
    ///     Determines whether the JSON value contains an object with duplicate property names.
    /// </summary>
    /// <param name="element">The JSON value to inspect.</param>
    /// <returns>
    ///     <see langword="true" /> if an object contains duplicate property names; otherwise,
    ///     <see langword="false" />.
    /// </returns>
    private static bool ContainsDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);

            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name) || ContainsDuplicateProperties(property.Value))
                {
                    return true;
                }
            }

            return false;
        }

        return element.ValueKind == JsonValueKind.Array && element.EnumerateArray().Any(ContainsDuplicateProperties);
    }

    private static string FixturePath(string fileName) => Path.Combine(
        RepositoryPaths.EngineProtocolV1,
        "fixtures",
        fileName);
}
