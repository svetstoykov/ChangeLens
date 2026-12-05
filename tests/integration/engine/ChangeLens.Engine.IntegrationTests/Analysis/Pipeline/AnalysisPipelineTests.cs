using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.ModelCompletion.Constants;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.Analysis.ReadingModel.Helpers;
using ChangeLens.Engine.Analysis.ReadingModel.Models;
using ChangeLens.Engine.IntegrationTests.Analysis.Pipeline.Support;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using ChangeLens.Engine.Protocol.Services;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ModelCompletionModel = ChangeLens.Core.ModelCompletion.Models.ModelCompletion;

namespace ChangeLens.Engine.IntegrationTests.Analysis.Pipeline;

/// <summary>
///     Verifies the production analysis pipeline end to end over real Git capture and inline protocol polling.
/// </summary>
public sealed class AnalysisPipelineTests
{
    /// <summary>Asynchronously verifies a mixed committed change publishes a reading model and its removals.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MixedCommittedChangeCompletesWithAReadingModel()
    {
        using var repository = CreateMixedChangeRepository();
        var client = new ScriptedModelCompletionClient(DraftForBinder);
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(60));

        var result = terminal.RootElement.GetProperty("result");
        Assert.Equal("completedWithLimitations", result.GetProperty("state").GetString());
        AssertTerminalFactPresent(result, "excludedUncommittedFiles");
        AssertTerminalFactPresent(result, "correspondenceCandidates");
        AssertTerminalFactPresent(result, "disclosedEvidenceNodes");
        AssertTerminalFactPresent(result, "validationRemovals");
        var readingModel = result.GetProperty("readingModel");
        var evidence = readingModel.GetProperty("evidence").EnumerateArray().ToArray();
        Assert.Contains(evidence, node => Text(node).Contains("committed-marker", StringComparison.Ordinal));
        Assert.DoesNotContain(evidence, node => Text(node).Contains("unstaged-marker", StringComparison.Ordinal));
        var limitations = readingModel.GetProperty("limitations").EnumerateArray().ToArray();
        Assert.Contains(limitations, limitation =>
            limitation.GetProperty("kind").GetString() == "uncommittedWorkExcluded"
            && limitation.GetProperty("path").ValueKind == JsonValueKind.Null);
        Assert.Contains(limitations, limitation =>
            limitation.GetProperty("path").GetString() == "assets/blob.bin"
            && limitation.GetProperty("kind").GetString() == "fileNotRead");
        var omissionSummaries = readingModel.GetProperty("omissionSummaries").EnumerateArray().ToArray();
        Assert.NotEmpty(omissionSummaries);
        Assert.All(omissionSummaries, summary =>
        {
            Assert.True(summary.TryGetProperty("totalCount", out _));
            Assert.True(summary.TryGetProperty("sampleCount", out _));
            Assert.True(summary.TryGetProperty("resolvedSampleCount", out _));
        });
        Assert.All(Statements(readingModel), statement => Assert.Equal("unchecked", statement.GetProperty("trust").GetString()));
        Assert.All(
            readingModel.GetProperty("areas").EnumerateArray()
                .SelectMany(area => area.GetProperty("relationships").EnumerateArray()),
            relationship => Assert.Equal("unchecked", relationship.GetProperty("trust").GetString()));
        var citations = readingModel.GetProperty("citations").EnumerateArray().ToArray();
        Assert.All(citations, citation =>
        {
            Assert.Equal("unchecked", citation.GetProperty("provenance").GetString());
            Assert.Empty(citation.GetProperty("focus").EnumerateArray());
        });
        var removals = result.GetProperty("validationRemovals").EnumerateArray().ToArray();
        var thesisRemoval = Assert.Single(removals, removal =>
            removal.GetProperty("scope").GetString() == "statement" && removal.GetProperty("id").GetString() == "thesis");
        Assert.Contains("missing", thesisRemoval.GetProperty("reason").GetString()!, StringComparison.Ordinal);
        Assert.Equal(1, client.CallCount);
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies a rejected thesis or an unknown dropped node id still publishes a reading model.</summary>
    /// <param name="rejectThesis">Whether the thesis cites only an undisclosed evidence node id.</param>
    /// <param name="dropUnknownNode">Whether the draft drops an undisclosed evidence node id.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ValidationFaultsOutsideTheReadingModelStillPublishIt(bool rejectThesis, bool dropUnknownNode)
    {
        using var repository = CreateCommittedChangeRepository();
        var client = new ScriptedModelCompletionClient(request => DraftForBinder(request, rejectThesis, dropUnknownNode));
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(60));

        var result = terminal.RootElement.GetProperty("result");
        Assert.NotEqual("failed", result.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Object, result.GetProperty("readingModel").ValueKind);
        var removals = result.GetProperty("validationRemovals").EnumerateArray().ToArray();
        Assert.Contains(removals, removal => removal.GetProperty("id").GetString() == "thesis");
        Assert.DoesNotContain(removals, removal => removal.GetProperty("scope").GetString() is "thesis" or "droppedNodeIds");
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies an echoed top-level response_format property still publishes a reading model with valid citations.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CuratorReplyWithEchoedResponseFormatPublishesReadingModelWithValidCitations()
    {
        using var repository = CreateCommittedChangeRepository();
        var client = new ScriptedModelCompletionClient(request =>
        {
            var draft = DraftForBinder(request).Data!;
            return Result.Success(Completion("{\"type\":\"json_object\"," + draft.Text[1..]));
        });
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(60));

        var result = terminal.RootElement.GetProperty("result");
        Assert.Equal("completed", result.GetProperty("state").GetString());
        var readingModel = result.GetProperty("readingModel");
        Assert.Equal(JsonValueKind.Object, readingModel.ValueKind);
        Assert.NotEmpty(readingModel.GetProperty("areas").EnumerateArray().ToArray());
        var evidenceIds = readingModel.GetProperty("evidence").EnumerateArray()
            .Select(node => node.GetProperty("nodeId").GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        var citations = readingModel.GetProperty("citations").EnumerateArray().ToArray();
        Assert.NotEmpty(citations);
        Assert.All(citations, citation => Assert.Contains(citation.GetProperty("nodeId").GetString()!, evidenceIds));
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies an unreadable curator draft fails the run without a reading model.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnreadableCuratorOutputFailsTheRun()
    {
        using var repository = CreateCommittedChangeRepository();
        var client = new ScriptedModelCompletionClient(_ => Result.Success(Completion("not a draft")));
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(30));

        var result = terminal.RootElement.GetProperty("result");
        Assert.Equal("failed", result.GetProperty("state").GetString());
        Assert.Equal("analysis.curatorOutputUnreadable", result.GetProperty("terminal").GetProperty("failureCode").GetString());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("readingModel").ValueKind);
        Assert.Equal(JsonValueKind.Null, result.GetProperty("validationRemovals").ValueKind);
        AssertTerminalFactPresent(result, "correspondenceCandidates");
        AssertTerminalFactPresent(result, "disclosedEvidenceNodes");
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies a provider failure forwards its stable code and stores no model.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ProviderFailureForwardsItsCodeWithoutAModel()
    {
        using var repository = CreateCommittedChangeRepository();
        var client = new ScriptedModelCompletionClient(_ => Result.Fail<ModelCompletionModel>(
            OperationError.ExternalDependencyFailure("provider unavailable", ModelCompletionErrorCode.ProviderUnavailable)));
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(30));

        var result = terminal.RootElement.GetProperty("result");
        Assert.Equal("failed", result.GetProperty("state").GetString());
        Assert.Equal("modelCompletion.providerUnavailable", result.GetProperty("terminal").GetProperty("failureCode").GetString());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("readingModel").ValueKind);
        AssertTerminalFactPresent(result, "correspondenceCandidates");
        AssertTerminalFactPresent(result, "disclosedEvidenceNodes");
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies the default provider configuration fails the run as not configured.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DefaultProviderConfigurationFailsAsNotConfigured()
    {
        using var repository = CreateCommittedChangeRepository();
        await using var host = await AnalysisPipelineTestHost.CreateAsync();
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(30));

        var result = terminal.RootElement.GetProperty("result");
        Assert.Equal("failed", result.GetProperty("state").GetString());
        Assert.Equal("modelCompletion.notConfigured", result.GetProperty("terminal").GetProperty("failureCode").GetString());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("readingModel").ValueKind);
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Verifies the projection budget rejects an over-limit model and accepts a large but bounded one.</summary>
    [Fact]
    public void ReadingProjectionBudgetEnforcesThePollResponseLimit()
    {
        var oversized = new AnalysisReadingProjection(new string('a', AnalysisRunLimits.MaximumPollResponseBytes), string.Empty);
        Assert.False(ReadingProjectionBudget.Fits(oversized));

        var evidence = new ReadingEvidenceResult(
            "n1", "a.txt", "after", 1, 1, true, false, false, new string('x', 8_000));
        var model = new ReadingModelResult(
            null, [], [], [evidence], [], [], [], [], new ReadingReviewResult("notRun", null, 0, null),
            new ReadingStructureResult(
                "notAnalyzed", 0, new ReadingRepositoryProfileResult([], []), [], new ReadingRelatedTestsResult(0, 0, false, [])));
        var serialized = new EngineProtocolSerializer().SerializeDocument(model);
        Assert.True(serialized.IsSuccess);
        Assert.True(serialized.Data!.Length > 8_000);
        Assert.True(ReadingProjectionBudget.Fits(new AnalysisReadingProjection(serialized.Data!, "[]")));
    }

    /// <summary>Verifies oversized structural evidence is trimmed before any review fallback.</summary>
    [Fact]
    public void StructuralBudgetTrimsRelatedTestsAndCitationSymbols()
    {
        var symbols = Enumerable.Range(0, 4_000)
            .Select(index => new ReadingCitationSymbolResult(
                $"claim-{index}", "n1", new string('s', 600), null, "method", 1, 2))
            .ToArray();
        var files = Enumerable.Range(0, 40)
            .Select(index => new ReadingRelatedTestFileResult(
                $"tests/Test{index}.cs", new string('a', 40), "csharp", "xUnit", ["changed"], ["src/a.cs"], [], [],
                Enumerable.Range(0, 30)
                    .Select(caseIndex => new ReadingRelatedTestCaseResult($"case-{caseIndex}-{new string('t', 400)}", 1))
                    .ToArray()))
            .ToArray();
        var structure = new ReadingStructureResult(
            "analyzed", 0, new ReadingRepositoryProfileResult([], []), symbols,
            new ReadingRelatedTestsResult(5, 40, false, files));
        var model = new ReadingModelResult(
            null, [], [], [], [], [], [], [], new ReadingReviewResult("notRun", null, 0, null), structure);
        var serializer = new EngineProtocolSerializer();

        var full = serializer.SerializeDocument(model).Data!;
        Assert.False(ReadingProjectionBudget.Fits(new AnalysisReadingProjection(full, "[]")));

        var withoutTests = structure with { RelatedTests = ReadingProjectionBudget.TrimRelatedTests(structure).RelatedTests };
        var trimmedTests = serializer.SerializeDocument(model with { Structural = withoutTests }).Data!;
        Assert.False(ReadingProjectionBudget.Fits(new AnalysisReadingProjection(trimmedTests, "[]")));

        var trimmedStructure = ReadingProjectionBudget.TrimCitationSymbols(withoutTests);
        var trimmedBoth = serializer.SerializeDocument(model with { Structural = trimmedStructure }).Data!;
        Assert.True(ReadingProjectionBudget.Fits(new AnalysisReadingProjection(trimmedBoth, "[]")));
        Assert.True(trimmedStructure.RelatedTests.Truncated);
        Assert.Empty(trimmedStructure.RelatedTests.Files);
        Assert.Empty(trimmedStructure.CitationSymbols);
    }

    private static Result<ModelCompletionModel> DraftForBinder(ModelCompletionRequest request) => DraftForBinder(request, false, false);

    private static Result<ModelCompletionModel> DraftForBinder(ModelCompletionRequest request, bool rejectThesis, bool dropUnknownNode)
    {
        using var binder = JsonDocument.Parse(request.UserMessage);
        var evidence = binder.RootElement.GetProperty("evidence").EnumerateArray().ToArray();
        var marker = evidence.FirstOrDefault(node => Text(node).Contains("committed-marker", StringComparison.Ordinal));
        var nodeId = (marker.ValueKind == JsonValueKind.Undefined ? evidence[0] : marker).GetProperty("nodeId").GetString()!;
        string[] thesisNodeIds = rejectThesis ? ["missing"] : [nodeId, "missing"];
        string[] droppedNodeIds = dropUnknownNode ? ["unknown-drop"] : [];
        return Result.Success(Completion(DraftJson(thesisNodeIds, evidence[0].GetProperty("nodeId").GetString()!, droppedNodeIds)));
    }

    private static string DraftJson(string[] thesisNodeIds, string trackNodeId, string[] droppedNodeIds) =>
        JsonSerializer.Serialize(new
        {
            thesis = new { text = "The committed change matters.", evidenceNodeIds = thesisNodeIds },
            tracks = new object[]
            {
                new
                {
                    id = "t1",
                    title = "Committed change",
                    summary = new { text = "The change is described.", evidenceNodeIds = new[] { trackNodeId } },
                    shape = "Walk",
                    participants = new object[]
                    {
                        new
                        {
                            id = "p1",
                            name = "Participant",
                            role = "Actor",
                            changed = true,
                            evidenceNodeIds = new[] { trackNodeId },
                        },
                    },
                    relationships = Array.Empty<object>(),
                    orderedSteps = new object[]
                    {
                        new { text = "The first step.", evidenceNodeIds = new[] { trackNodeId } },
                    },
                    purposes = Array.Empty<object>(),
                },
            },
            droppedNodeIds,
        });

    private static ModelCompletionModel Completion(string text) => new("scripted-model", text, 1.0, 1, 1, null, null, false);

    private static string Text(JsonElement evidence) => evidence.GetProperty("text").GetString() ?? string.Empty;

    private static IEnumerable<JsonElement> Statements(JsonElement readingModel)
    {
        if (readingModel.GetProperty("thesis").ValueKind == JsonValueKind.Object)
        {
            yield return readingModel.GetProperty("thesis");
        }

        foreach (var area in readingModel.GetProperty("areas").EnumerateArray())
        {
            if (area.GetProperty("summary").ValueKind == JsonValueKind.Object)
            {
                yield return area.GetProperty("summary");
            }

            foreach (var step in area.GetProperty("orderedSteps").EnumerateArray())
            {
                yield return step;
            }

            foreach (var purpose in area.GetProperty("purposes").EnumerateArray())
            {
                yield return purpose;
            }
        }
    }

    private static void AssertTerminalFactPresent(JsonElement result, string kind) =>
        Assert.Contains(result.GetProperty("facts").EnumerateArray(), fact => fact.GetProperty("kind").GetString() == kind);

    private static TemporaryGitRepository CreateCommittedChangeRepository()
    {
        var repository = TemporaryGitRepository.CreateUnborn();
        repository.CommitFileToTarget("src/app.txt", "public static string Value()\n{\n    return \"original\";\n}\n");
        repository.CommitFileAtHead("src/app.txt", "public static string Value()\n{\n    return \"committed-marker\";\n}\n");
        return repository;
    }

    private static TemporaryGitRepository CreateMixedChangeRepository()
    {
        var repository = CreateCommittedChangeRepository();
        repository.CommitRenameAtHead("src/app.txt", "src/app-renamed.txt");
        repository.CommitBinaryFileAtHead("assets/blob.bin", [0x00, 0x01, 0x02, 0x03]);
        repository.WriteFile("src/app-renamed.txt", "public static string Value()\n{\n    return \"committed-marker\";\n}\n" +
            "// unstaged-marker\n");
        return repository;
    }
}