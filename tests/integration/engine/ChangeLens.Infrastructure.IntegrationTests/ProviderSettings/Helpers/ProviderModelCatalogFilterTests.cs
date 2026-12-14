using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Helpers;

/// <summary>
///     Verifies the catalog filter keeps only models that can serve a ChangeLens analysis request.
/// </summary>
public sealed class ProviderModelCatalogFilterTests
{
    /// <summary>
    ///     Verifies compatible models stay listed while capability and limit violations are dropped or recorded.
    /// </summary>
    [Fact]
    public void Filter_KeepsCompatibleModelsAndRecordsCapabilityIncompatibility()
    {
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();
        CatalogModel[] models =
        [
            ProviderModelFixtures.CreateModel(identifier: "provider/compatible"),
            ProviderModelFixtures.CreateModel(
                identifier: "provider/missing-limits", contextWindowTokens: 0, maxOutputTokens: 0),
            ProviderModelFixtures.CreateModel(identifier: "provider/output-above-context", maxOutputTokens: 200_001),
            ProviderModelFixtures.CreateModel(identifier: "provider/non-positive-output", maxOutputTokens: 0),
            ProviderModelFixtures.CreateModel(
                identifier: "provider/context-below-window", contextWindowTokens: 169_999),
            ProviderModelFixtures.CreateModel(identifier: "provider/input-too-small", inputLimitTokens: 69_076),
            ProviderModelFixtures.CreateModel(identifier: "provider/image-output", outputModalities: ["image"]),
            ProviderModelFixtures.CreateModel(identifier: "provider/no-structured-output", structuredOutput: false),
            ProviderModelFixtures.CreateModel(identifier: "provider/unknown-structured-output", structuredOutput: null),
            ProviderModelFixtures.CreateModel(identifier: "provider/image-input", inputModalities: ["image"]),
            ProviderModelFixtures.CreateModel(identifier: "provider/invalid\nidentifier"),
        ];

        var result = ProviderModelCatalogFilter.Filter(models, binderOptions);

        Assert.Equal(
            ["provider/compatible", "provider/unknown-structured-output"],
            result.CompatibleModels.Select(model => model.Identifier));
        Assert.Equal(
            ["provider/image-output", "provider/no-structured-output", "provider/image-input"],
            result.IncompatibleIdentifiers);
    }

    /// <summary>
    ///     Verifies the configured binder window and the reserved input budget are inclusive lower bounds.
    /// </summary>
    [Fact]
    public void Filter_AcceptsBinderWindowAndReservedInputBoundaries()
    {
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();
        CatalogModel[] models =
        [
            ProviderModelFixtures.CreateModel(
                identifier: "provider/window-boundary", contextWindowTokens: 170_000, maxOutputTokens: 8_192),
            ProviderModelFixtures.CreateModel(
                identifier: "provider/input-boundary",
                contextWindowTokens: 200_000,
                inputLimitTokens: ProviderModelFixtures.ShippedReservedInputTokens),
        ];

        var result = ProviderModelCatalogFilter.Filter(models, binderOptions);

        Assert.Equal(models, result.CompatibleModels);
        Assert.Empty(result.IncompatibleIdentifiers);
    }

    /// <summary>
    ///     Verifies the same model identifier under two providers stays two separate catalog records.
    /// </summary>
    [Fact]
    public void Filter_KeepsIdenticalIdentifiersFromDifferentProvidersSeparate()
    {
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();
        CatalogModel[] models =
        [
            ProviderModelFixtures.CreateModel(
                ProviderSettingsConstants.OpenAiProvider, "provider/model-1", "Shared Model"),
            ProviderModelFixtures.CreateModel(
                ProviderSettingsConstants.AnthropicProvider, "provider/model-1", "Shared Model"),
        ];

        var result = ProviderModelCatalogFilter.Filter(models, binderOptions);

        Assert.Equal(2, result.CompatibleModels.Count);
        Assert.Equal(
            [ProviderSettingsConstants.OpenAiProvider, ProviderSettingsConstants.AnthropicProvider],
            result.CompatibleModels.Select(model => model.Provider));
    }

    /// <summary>
    ///     Verifies a model is dropped when its output-token limit exceeds its context window.
    /// </summary>
    [Fact]
    public void Filter_DropsOutputAboveContext()
    {
        var models = new[] { ProviderModelFixtures.CreateModel(maxOutputTokens: 200_001) };

        var result = ProviderModelCatalogFilter.Filter(models, ProviderModelFixtures.CreateBinderOptions());

        Assert.Empty(result.CompatibleModels);
    }
}
