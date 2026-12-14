using System.Text;
using System.Text.Json.Nodes;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using ChangeLens.Infrastructure.ProviderSettings.Helpers;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Helpers;

/// <summary>
///     Verifies the strict bundled catalog JSON contract.
/// </summary>
public sealed class ProviderModelCatalogJsonTests
{
    /// <summary>
    ///     Verifies a valid document reads into the expected snapshot and model fields.
    /// </summary>
    [Fact]
    public void Read_ReturnsValidSnapshot()
    {
        var result = ReadJson(CreateDocument().ToJsonString());

        Assert.True(result.IsSuccess);
        var snapshot = result.Data!;
        Assert.Equal(ProviderSettingsConstants.CurrentCatalogVersion, snapshot.Version);
        Assert.Equal(ProviderSettingsConstants.CatalogSource, snapshot.Source);
        Assert.Equal(ProviderModelFixtures.SnapshotRetrievedAt, snapshot.RetrievedAt);
        var model = Assert.Single(snapshot.Models);
        Assert.Equal(ProviderSettingsConstants.OpenAiProvider, model.Provider);
        Assert.Equal("provider/model-1", model.Identifier);
        Assert.Equal("Model One", model.DisplayName);
        Assert.Equal(["text", "image"], model.InputModalities);
        Assert.Equal(["text"], model.OutputModalities);
        Assert.True(model.StructuredOutput);
        Assert.Equal(200_000, model.ContextWindowTokens);
        Assert.Equal(8_192, model.MaxOutputTokens);
        Assert.Equal(100_000, model.InputLimitTokens);
        Assert.Equal(["provider/pro-model"], snapshot.IncompatibleIdentifiers[ProviderSettingsConstants.OpenAiProvider]);
    }

    /// <summary>
    ///     Verifies a record without the optional structured-output flag and input limit reads with null values.
    /// </summary>
    [Fact]
    public void Read_AllowsMissingOptionalModelFields()
    {
        var document = CreateDocument();
        var providers = (JsonObject)document["providers"]!;
        var models = (JsonArray)providers[ProviderSettingsConstants.OpenAiProvider]!;
        var model = (JsonObject)models[0]!;
        model.Remove("structuredOutput");
        model.Remove("inputLimitTokens");

        var result = ReadJson(document.ToJsonString());

        Assert.True(result.IsSuccess);
        var readModel = Assert.Single(result.Data!.Models);
        Assert.Null(readModel.StructuredOutput);
        Assert.Null(readModel.InputLimitTokens);
    }

    /// <summary>
    ///     Verifies a document without the optional incompatible-model map reads with an empty map.
    /// </summary>
    [Fact]
    public void Read_AllowsMissingIncompatibleModels()
    {
        var document = CreateDocument();
        document.Remove("incompatibleModels");

        var result = ReadJson(document.ToJsonString());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Data!.IncompatibleIdentifiers);
    }

    /// <summary>
    ///     Verifies malformed model records are dropped individually without failing the document.
    /// </summary>
    [Fact]
    public void Read_DropsMalformedModelRecords()
    {
        var document = CreateDocument();
        var providers = (JsonObject)document["providers"]!;
        var models = (JsonArray)providers[ProviderSettingsConstants.OpenAiProvider]!;
        foreach (var malformed in CreateMalformedModels())
        {
            models.Add(malformed);
        }

        var result = ReadJson(document.ToJsonString());

        Assert.True(result.IsSuccess);
        var model = Assert.Single(result.Data!.Models);
        Assert.Equal("provider/model-1", model.Identifier);
    }

    /// <summary>
    ///     Verifies documents with an invalid identity, provider grouping, or record shape read as unreadable.
    /// </summary>
    [Fact]
    public void Read_RejectsInvalidDocuments()
    {
        foreach (var document in CreateUnreadableDocuments())
        {
            AssertUnreadable(ReadJson(document));
        }
    }

    /// <summary>
    ///     Verifies empty and oversized content reads as unreadable.
    /// </summary>
    [Fact]
    public void Read_RejectsEmptyAndOversizedContent()
    {
        AssertUnreadable(ProviderModelCatalogJson.Read(ReadOnlyMemory<byte>.Empty));
        AssertUnreadable(ProviderModelCatalogJson.Read(new byte[ProviderModelCatalogConstants.MaximumCatalogBytes + 1]));
    }

    private static JsonObject CreateDocument() => new()
    {
        ["version"] = ProviderSettingsConstants.CurrentCatalogVersion,
        ["source"] = ProviderSettingsConstants.CatalogSource,
        ["retrievedAt"] = "2026-12-14",
        ["providers"] = new JsonObject
        {
            [ProviderSettingsConstants.OpenAiProvider] = new JsonArray(CreateModel()),
            [ProviderSettingsConstants.AnthropicProvider] = new JsonArray(),
        },
        ["incompatibleModels"] = new JsonObject
        {
            [ProviderSettingsConstants.OpenAiProvider] = new JsonArray("provider/pro-model"),
        },
    };

    private static JsonObject CreateModel(string identifier = "provider/model-1") => new()
    {
        ["id"] = identifier,
        ["name"] = "Model One",
        ["inputModalities"] = new JsonArray("text", "image"),
        ["outputModalities"] = new JsonArray("text"),
        ["structuredOutput"] = true,
        ["contextWindowTokens"] = 200_000,
        ["maxOutputTokens"] = 8_192,
        ["inputLimitTokens"] = 100_000,
    };

    private static IEnumerable<JsonNode> CreateMalformedModels()
    {
        yield return "not-an-object";
        yield return CreateChangedModel(model => model.Remove("id"));
        yield return CreateChangedModel(model => model["id"] = string.Empty);
        yield return CreateChangedModel(model => model["id"] = "provider\nmodel");
        yield return CreateChangedModel(model => model["id"] = new string('m', 257));
        yield return CreateChangedModel(model => model.Remove("name"));
        yield return CreateChangedModel(model => model["name"] = 42);
        yield return CreateChangedModel(model => model.Remove("inputModalities"));
        yield return CreateChangedModel(model => model["inputModalities"] = "text");
        yield return CreateChangedModel(model => model["inputModalities"] = new JsonArray("text", 1));
        yield return CreateChangedModel(model => model.Remove("outputModalities"));
        yield return CreateChangedModel(model => model["structuredOutput"] = "yes");
        yield return CreateChangedModel(model => model.Remove("contextWindowTokens"));
        yield return CreateChangedModel(model => model["contextWindowTokens"] = "200000");
        yield return CreateChangedModel(model => model["contextWindowTokens"] = 1.5);
        yield return CreateChangedModel(model => model.Remove("maxOutputTokens"));
        yield return CreateChangedModel(model => model["inputLimitTokens"] = "100000");
    }

    private static JsonObject CreateChangedModel(Action<JsonObject> change)
    {
        var model = CreateModel();
        change(model);
        return model;
    }

    private static IEnumerable<string> CreateUnreadableDocuments()
    {
        yield return "[]";
        yield return """{"version":1,"source":""";
        yield return CreateChangedDocument(document => document["version"] = 2);
        yield return CreateChangedDocument(document => document["version"] = "1");
        yield return CreateChangedDocument(document => document.Remove("version"));
        yield return CreateChangedDocument(document => document["source"] = "https://example.test/api.json");
        yield return CreateChangedDocument(document => document.Remove("source"));
        yield return CreateChangedDocument(document => document["retrievedAt"] = "14-12-2026");
        yield return CreateChangedDocument(document => document.Remove("retrievedAt"));
        yield return CreateChangedDocument(document => document.Remove("providers"));
        yield return CreateChangedDocument(document => document["providers"] = new JsonArray());
        yield return CreateChangedDocument(
            document => document["providers"] = new JsonObject { ["unknown"] = new JsonArray() });
        yield return CreateChangedDocument(
            document => document["providers"] = new JsonObject
            {
                [ProviderSettingsConstants.LocalProvider] = new JsonArray(),
            });
        yield return CreateChangedDocument(
            document => document["providers"] = new JsonObject
            {
                [ProviderSettingsConstants.OpenAiProvider] = new JsonObject(),
            });
        yield return CreateChangedDocument(document => document["incompatibleModels"] = new JsonArray());
        yield return CreateChangedDocument(
            document => document["incompatibleModels"] = new JsonObject { ["unknown"] = new JsonArray() });
        yield return CreateChangedDocument(
            document => document["incompatibleModels"] = new JsonObject
            {
                [ProviderSettingsConstants.OpenAiProvider] = "provider/pro-model",
            });
        yield return CreateChangedDocument(
            document => document["incompatibleModels"] = new JsonObject
            {
                [ProviderSettingsConstants.OpenAiProvider] = new JsonArray(" provider/model-1"),
            });
        yield return
            """{"version":1,"source":"https://models.dev/api.json","retrievedAt":"2026-12-14","providers":{"openai":[],"openai":[]}}""";
    }

    private static string CreateChangedDocument(Action<JsonObject> change)
    {
        var document = CreateDocument();
        change(document);
        return document.ToJsonString();
    }

    private static Result<ProviderModelCatalogSnapshot> ReadJson(string document) =>
        ProviderModelCatalogJson.Read(Encoding.UTF8.GetBytes(document));

    private static void AssertUnreadable(Result<ProviderModelCatalogSnapshot> result)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorType.UnprocessableInput, error.Type);
        Assert.Equal(ProviderSettingsErrorCode.CatalogUnreadable, error.Code);
    }
}
