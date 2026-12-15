using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using ChangeLens.Infrastructure.ProviderSettings.Services;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Services;

/// <summary>
///     Verifies the provider model query service over a fixed catalog snapshot.
/// </summary>
public sealed class EmbeddedProviderModelQueryServiceTests
{
    /// <summary>
    ///     Verifies models return ordered by display name with their limits and manual-entry eligibility.
    /// </summary>
    [Fact]
    public void List_ReturnsModelsOrderedByDisplayNameWithLimits()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot(
            [
                ProviderModelFixtures.CreateModel(identifier: "provider/zulu", displayName: "Zulu"),
                ProviderModelFixtures.CreateModel(
                    identifier: "provider/alpha",
                    displayName: "alpha",
                    contextWindowTokens: 400_000,
                    maxOutputTokens: 16_384,
                    inputLimitTokens: 200_000),
                ProviderModelFixtures.CreateModel(identifier: "provider/beta", displayName: "Beta"),
            ]);
        var service = CreateService(snapshot, ProviderModelFixtures.CreateBinderOptions());

        var result = service.List(ProviderSettingsConstants.OpenAiProvider);

        Assert.True(result.IsSuccess);
        Assert.True(result.Data!.AllowsManualEntry);
        Assert.Equal(
            [
                new ProviderModelOption("provider/alpha", "alpha", 400_000, 16_384, 200_000),
                new ProviderModelOption("provider/beta", "Beta", 200_000, 8_192),
                new ProviderModelOption("provider/zulu", "Zulu", 200_000, 8_192),
            ],
            result.Data.Models);
    }

    /// <summary>
    ///     Verifies the same model identity under two providers stays separate per provider list.
    /// </summary>
    [Fact]
    public void List_KeepsIdenticalModelIdentitySeparatePerProvider()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot(
            [
                ProviderModelFixtures.CreateModel(
                    ProviderSettingsConstants.OpenAiProvider, "provider/model-1", "Shared Model", maxOutputTokens: 8_192),
                ProviderModelFixtures.CreateModel(
                    ProviderSettingsConstants.AnthropicProvider, "provider/model-1", "Shared Model",
                    maxOutputTokens: 4_096),
            ]);
        var service = CreateService(snapshot, ProviderModelFixtures.CreateBinderOptions());

        var openAi = service.List(ProviderSettingsConstants.OpenAiProvider);
        var anthropic = service.List(ProviderSettingsConstants.AnthropicProvider);

        Assert.Equal(
            [new ProviderModelOption("provider/model-1", "Shared Model", 200_000, 8_192)], openAi.Data!.Models);
        Assert.Equal(
            [new ProviderModelOption("provider/model-1", "Shared Model", 200_000, 4_096)], anthropic.Data!.Models);
    }

    /// <summary>
    ///     Verifies the service re-applies the configured binder window before returning snapshot models.
    /// </summary>
    [Fact]
    public void List_ReAppliesConfiguredBinderLimits()
    {
        var snapshot = ProviderModelFixtures.CreateSnapshot(
            [
                ProviderModelFixtures.CreateModel(identifier: "provider/below-window", contextWindowTokens: 100_000),
                ProviderModelFixtures.CreateModel(identifier: "provider/output-above-context", maxOutputTokens: 200_001),
                ProviderModelFixtures.CreateModel(identifier: "provider/compatible"),
            ]);
        var service = CreateService(snapshot, ProviderModelFixtures.CreateBinderOptions());

        var result = service.List(ProviderSettingsConstants.OpenAiProvider);

        Assert.Equal(["provider/compatible"], result.Data!.Models.Select(model => model.Identifier));
    }

    /// <summary>
    ///     Verifies manual-entry eligibility differs per provider and local has no catalog models.
    /// </summary>
    [Fact]
    public void List_ReportsManualEntryEligibilityAndEmptyLocalCatalog()
    {
        var failingSource = new StubProviderModelCatalogSource(
            Result.Fail<ProviderModelCatalogSnapshot>(
                OperationError.UnprocessableInput("unreadable", ProviderSettingsErrorCode.CatalogUnreadable)));
        var localOnlyService = new EmbeddedProviderModelQueryService(
            failingSource, ProviderModelFixtures.CreateBinderOptions());
        var service = CreateService(ProviderModelFixtures.CreateSnapshot([]), ProviderModelFixtures.CreateBinderOptions());

        var local = localOnlyService.List(ProviderSettingsConstants.LocalProvider);

        Assert.True(local.IsSuccess);
        Assert.Empty(local.Data!.Models);
        Assert.True(local.Data.AllowsManualEntry);
        Assert.True(service.List(ProviderSettingsConstants.OpenAiProvider).Data!.AllowsManualEntry);
        Assert.True(service.List(ProviderSettingsConstants.OpenRouterProvider).Data!.AllowsManualEntry);
        Assert.False(service.List(ProviderSettingsConstants.OpenCodeProvider).Data!.AllowsManualEntry);
    }

    /// <summary>
    ///     Verifies an unsupported provider fails with the stable invalid-provider code.
    /// </summary>
    [Fact]
    public void List_RejectsUnsupportedProvider()
    {
        var service = CreateService(ProviderModelFixtures.CreateSnapshot([]), ProviderModelFixtures.CreateBinderOptions());

        var result = service.List("unknownProvider");

        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(ProviderSettingsErrorCode.InvalidProvider, error.Code);
        Assert.DoesNotContain("unknownProvider", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Verifies an unreadable catalog fails the provider query with the catalog error code.
    /// </summary>
    [Fact]
    public void List_PropagatesUnreadableCatalogFailure()
    {
        var source = new StubProviderModelCatalogSource(
            Result.Fail<ProviderModelCatalogSnapshot>(
                OperationError.UnprocessableInput("unreadable", ProviderSettingsErrorCode.CatalogUnreadable)));
        var service = new EmbeddedProviderModelQueryService(source, ProviderModelFixtures.CreateBinderOptions());

        var result = service.List(ProviderSettingsConstants.OpenAiProvider);

        Assert.True(result.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.CatalogUnreadable, Assert.Single(result.Errors).Code);
    }

    private static EmbeddedProviderModelQueryService CreateService(
        ProviderModelCatalogSnapshot snapshot,
        EvidenceBinderOptions binderOptions) =>
        new(new StubProviderModelCatalogSource(Result.Success(snapshot)), binderOptions);
}
