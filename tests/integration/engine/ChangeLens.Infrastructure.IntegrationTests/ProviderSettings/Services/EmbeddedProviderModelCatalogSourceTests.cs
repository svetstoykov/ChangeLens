using System.Text.Json;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using ChangeLens.Infrastructure.ProviderSettings.Services;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Services;

/// <summary>
///     Verifies the catalog snapshot embedded in the Infrastructure assembly.
/// </summary>
public sealed class EmbeddedProviderModelCatalogSourceTests
{
    /// <summary>
    ///     Verifies the real snapshot loads and every listed model satisfies the shared validator under the shipped binder budget.
    /// </summary>
    [Fact]
    public void Read_LoadsRealSnapshotAndEveryListedModelPassesValidation()
    {
        var source = new EmbeddedProviderModelCatalogSource();
        var binderOptions = ProviderModelFixtures.CreateBinderOptions();

        var result = source.Read();

        Assert.True(result.IsSuccess);
        var snapshot = result.Data!;
        Assert.Equal(ProviderSettingsConstants.CurrentCatalogVersion, snapshot.Version);
        Assert.Equal(ProviderSettingsConstants.CatalogSource, snapshot.Source);
        Assert.NotEqual(default, snapshot.RetrievedAt);
        Assert.NotEmpty(snapshot.Models);
        Assert.Equal(
            ProviderSettingsConstants.CatalogProviders.Order(StringComparer.Ordinal),
            snapshot.Models.Select(model => model.Provider).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        foreach (var model in snapshot.Models)
        {
            Assert.True(ProviderModelValidator.IsValidModelIdentifier(model.Identifier));
            Assert.False(string.IsNullOrWhiteSpace(model.DisplayName));
            Assert.Contains("text", model.InputModalities);
            Assert.Contains("text", model.OutputModalities);
            var selection = new ProviderModelSelection(
                model.Provider, model.Identifier, model.ContextWindowTokens, model.MaxOutputTokens, model.InputLimitTokens);
            Assert.True(
                ProviderModelValidator.Validate(selection, snapshot, binderOptions).IsSuccess,
                $"{model.Provider}/{model.Identifier}");
        }

        var duplicateCount = snapshot.Models
            .GroupBy(model => (model.Provider, model.Identifier))
            .Count(group => group.Count() > 1);
        Assert.Equal(0, duplicateCount);
    }

    /// <summary>
    ///     Verifies the recorded incompatible identifiers are well-formed and absent from the listed models.
    /// </summary>
    [Fact]
    public void Read_RecordsIncompatibleIdentifiersThatAreNotListed()
    {
        var snapshot = new EmbeddedProviderModelCatalogSource().Read().Data!;

        foreach (var (provider, identifiers) in snapshot.IncompatibleIdentifiers)
        {
            Assert.Contains(provider, ProviderSettingsConstants.CatalogProviders);
            foreach (var identifier in identifiers)
            {
                Assert.True(ProviderModelValidator.IsValidModelIdentifier(identifier));
                Assert.DoesNotContain(
                    snapshot.Models,
                    model => model.Provider == provider && model.Identifier == identifier);
            }
        }
    }

    /// <summary>
    ///     Verifies the bundled JSON keeps only the six mapped providers and the declared model fields.
    /// </summary>
    [Fact]
    public void Snapshot_ContainsOnlySupportedProvidersAndDeclaredFields()
    {
        var assembly = typeof(EmbeddedProviderModelCatalogSource).Assembly;
        using var stream = assembly.GetManifestResourceStream(ProviderModelCatalogConstants.ResourceName);
        Assert.NotNull(stream);
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        HashSet<string> allowedModelFields = new(StringComparer.Ordinal)
        {
            "id",
            "name",
            "inputModalities",
            "outputModalities",
            "structuredOutput",
            "contextWindowTokens",
            "maxOutputTokens",
            "inputLimitTokens",
        };

        Assert.Equal(
            ["incompatibleModels", "providers", "retrievedAt", "source", "version"],
            root.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        var providers = root.GetProperty("providers");
        Assert.Equal(
            ProviderSettingsConstants.CatalogProviders.Order(StringComparer.Ordinal),
            providers.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        foreach (var provider in providers.EnumerateObject())
        {
            foreach (var model in provider.Value.EnumerateArray())
            {
                Assert.All(model.EnumerateObject(), property => Assert.Contains(property.Name, allowedModelFields));
            }
        }
    }
}
