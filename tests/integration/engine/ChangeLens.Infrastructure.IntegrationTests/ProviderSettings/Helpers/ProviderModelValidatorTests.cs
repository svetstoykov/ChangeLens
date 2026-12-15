using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Helpers;

/// <summary>
///     Verifies the shared model and token-limit rules used by the catalog and manual entry.
/// </summary>
public sealed class ProviderModelValidatorTests
{
    /// <summary>
    ///     Verifies every provider that accepts a manual model entry validates a well-formed manual selection.
    /// </summary>
    [Fact]
    public void Validate_AcceptsManualEntryForProvidersThatAllowIt()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot([]);
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();
        string[] providers =
        [
            ProviderSettingsConstants.OpenAiProvider,
            ProviderSettingsConstants.AnthropicProvider,
            ProviderSettingsConstants.GeminiProvider,
            ProviderSettingsConstants.DeepSeekProvider,
            ProviderSettingsConstants.OpenRouterProvider,
            ProviderSettingsConstants.LocalProvider,
        ];

        foreach (var provider in providers)
        {
            var selection = ProviderModelFixtures.CreateSelection(provider, model: "provider/manual-model");

            var result = ProviderModelValidator.Validate(selection, snapshot, binderOptions);

            Assert.True(result.IsSuccess);
        }
    }

    /// <summary>
    ///     Verifies a catalog model validates for a provider that rejects manual entry.
    /// </summary>
    [Fact]
    public void Validate_AcceptsCatalogModelForProviderWithoutManualEntry()
    {
        var catalogModel = ProviderModelFixtures.CreateModel(
            ProviderSettingsConstants.OpenCodeProvider, "opencode/model-1");
        var snapshot = ProviderModelFixtures.CreateSnapshot([catalogModel]);
        var selection = new ProviderModelSelection(
            ProviderSettingsConstants.OpenCodeProvider, "opencode/model-1", 200_000, 8_192);

        var result = ProviderModelValidator.Validate(
            selection, snapshot, ProviderModelFixtures.CreateBinderOptions());

        Assert.True(result.IsSuccess);
    }

    /// <summary>
    ///     Verifies a catalog model validates with corrected limits that still satisfy the shared limit rules.
    /// </summary>
    [Fact]
    public void Validate_AcceptsCorrectedLimitsForCatalogModel()
    {
        var catalogModel = ProviderModelFixtures.CreateModel(
            identifier: "provider/model-1", contextWindowTokens: 200_000, maxOutputTokens: 8_192);
        var snapshot = ProviderModelFixtures.CreateSnapshot([catalogModel]);
        var selection = ProviderModelFixtures.CreateSelection(
            model: "provider/model-1", contextWindowTokens: 400_000, maxOutputTokens: 16_384);

        var result = ProviderModelValidator.Validate(
            selection, snapshot, ProviderModelFixtures.CreateBinderOptions());

        Assert.True(result.IsSuccess);
    }

    /// <summary>
    ///     Verifies the inclusive context, output, and reserved-input boundaries validate.
    /// </summary>
    [Fact]
    public void Validate_AcceptsLimitBoundaries()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot([]);
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();
        ProviderModelSelection[] selections =
        [
            ProviderModelFixtures.CreateSelection(
                contextWindowTokens: ProviderModelFixtures.ShippedContextWindowTokens, maxOutputTokens: 8_192),
            ProviderModelFixtures.CreateSelection(contextWindowTokens: 200_000, maxOutputTokens: 200_000),
            ProviderModelFixtures.CreateSelection(
                contextWindowTokens: 200_000,
                inputLimitTokens: ProviderModelFixtures.ShippedReservedInputTokens),
            ProviderModelFixtures.CreateSelection(
                model: new string('m', ProviderSettingsConstants.MaximumModelLength)),
        ];

        foreach (var selection in selections)
        {
            Assert.True(ProviderModelValidator.Validate(selection, snapshot, binderOptions).IsSuccess);
        }
    }

    /// <summary>
    ///     Verifies a manual model entry is rejected for OpenCode, which accepts only catalog models.
    /// </summary>
    [Fact]
    public void Validate_RejectsManualEntryForOpenCode()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot([]);
        var selection = ProviderModelFixtures.CreateSelection(
            ProviderSettingsConstants.OpenCodeProvider, "opencode/manual-model");

        var result = ProviderModelValidator.Validate(
            selection, snapshot, ProviderModelFixtures.CreateBinderOptions());

        AssertFailure(result, "model", ProviderSettingsErrorCode.ManualEntryNotAllowed);
        Assert.DoesNotContain("opencode/manual-model", result.Errors[0].Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Verifies a manual entry cannot reintroduce an identifier the catalog dropped for capability reasons.
    /// </summary>
    [Fact]
    public void Validate_RejectsManualEntryMatchingKnownIncompatibleRecord()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot(
            [],
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                [ProviderSettingsConstants.OpenAiProvider] = ["provider/pro-model"],
            });
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();

        var knownIncompatible = ProviderModelValidator.Validate(
            ProviderModelFixtures.CreateSelection(model: "provider/pro-model"), snapshot, binderOptions);
        var otherProvider = ProviderModelValidator.Validate(
            ProviderModelFixtures.CreateSelection(
                ProviderSettingsConstants.OpenRouterProvider, model: "provider/pro-model"), snapshot, binderOptions);

        AssertFailure(knownIncompatible, "model", ProviderSettingsErrorCode.IncompatibleModel);
        Assert.DoesNotContain("provider/pro-model", knownIncompatible.Errors[0].Message, StringComparison.Ordinal);
        Assert.True(otherProvider.IsSuccess);
    }

    /// <summary>
    ///     Verifies malformed context, output, and input limits fail with the shared limit code and field name.
    /// </summary>
    [Fact]
    public void Validate_RejectsInvalidLimits()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot([]);
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();
        (ProviderModelSelection Selection, string Field)[] invalidSelections =
        [
            (ProviderModelFixtures.CreateSelection(contextWindowTokens: 0), "contextWindowTokens"),
            (ProviderModelFixtures.CreateSelection(
                contextWindowTokens: ProviderModelFixtures.ShippedContextWindowTokens - 1), "contextWindowTokens"),
            (ProviderModelFixtures.CreateSelection(maxOutputTokens: 0), "maxOutputTokens"),
            (ProviderModelFixtures.CreateSelection(maxOutputTokens: 200_001), "maxOutputTokens"),
            (ProviderModelFixtures.CreateSelection(inputLimitTokens: 0), "inputLimitTokens"),
            (ProviderModelFixtures.CreateSelection(
                contextWindowTokens: 200_000, inputLimitTokens: 200_001), "inputLimitTokens"),
            (ProviderModelFixtures.CreateSelection(
                inputLimitTokens: ProviderModelFixtures.ShippedReservedInputTokens - 1), "inputLimitTokens"),
        ];

        foreach (var (selection, field) in invalidSelections)
        {
            var result = ProviderModelValidator.Validate(selection, snapshot, binderOptions);

            AssertFailure(result, field, ProviderSettingsErrorCode.InvalidLimits);
        }
    }

    /// <summary>
    ///     Verifies a catalog model cannot bypass the shared limit rules with capabilities the catalog grants.
    /// </summary>
    [Fact]
    public void Validate_AppliesSharedLimitRulesToCatalogModels()
    {
        var catalogModel = ProviderModelFixtures.CreateModel(
            identifier: "provider/catalog-model", contextWindowTokens: 200_000);
        var snapshot = ProviderModelFixtures.CreateSnapshot([catalogModel]);
        var selection = ProviderModelFixtures.CreateSelection(
            model: "provider/catalog-model", maxOutputTokens: 200_001);

        var result = ProviderModelValidator.Validate(
            selection, snapshot, ProviderModelFixtures.CreateBinderOptions());

        AssertFailure(result, "maxOutputTokens", ProviderSettingsErrorCode.InvalidLimits);
    }

    /// <summary>
    ///     Verifies untrimmed, multiline, empty, and overlong model identifiers are rejected without echo.
    /// </summary>
    [Fact]
    public void Validate_RejectsInvalidModelIdentifiers()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot([]);
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();
        string[] invalidIdentifiers =
        [
            string.Empty,
            " provider/model-1",
            "provider/model-1 ",
            "provider\nmodel-1",
            "provider\rmodel-1",
            new string('m', ProviderSettingsConstants.MaximumModelLength + 1),
        ];

        foreach (var identifier in invalidIdentifiers)
        {
            var selection = ProviderModelFixtures.CreateSelection(model: identifier);

            var result = ProviderModelValidator.Validate(selection, snapshot, binderOptions);

            AssertFailure(result, "model", ProviderSettingsErrorCode.InvalidModel);
        }

        var sentinel = ProviderModelValidator.Validate(
            ProviderModelFixtures.CreateSelection(model: "SENTINEL-0001\nmodel"), snapshot, binderOptions);
        Assert.DoesNotContain("SENTINEL-0001", sentinel.Errors[0].Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Verifies an unsupported provider identifier is rejected.
    /// </summary>
    [Fact]
    public void Validate_RejectsUnsupportedProvider()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot([]);
        var selection = ProviderModelFixtures.CreateSelection(provider: "unknownProvider");

        var result = ProviderModelValidator.Validate(
            selection, snapshot, ProviderModelFixtures.CreateBinderOptions());

        AssertFailure(result, "provider", ProviderSettingsErrorCode.InvalidProvider);
        Assert.DoesNotContain("unknownProvider", result.Errors[0].Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Verifies the reserved input budget derives from the shipped binder settings.
    /// </summary>
    [Fact]
    public void GetReservedInputTokens_MatchesShippedBinderBudget()
    {
        var reserved = ProviderModelValidator.GetReservedInputTokens(ProviderModelFixtures.CreateBinderOptions());

        Assert.Equal(ProviderModelFixtures.ShippedReservedInputTokens, reserved);
    }

    private static void AssertFailure(Result result, string field, string code)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(code, error.Code);
        Assert.Contains($"'{field}'", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("SENTINEL-0001", error.Message, StringComparison.Ordinal);
    }
}
