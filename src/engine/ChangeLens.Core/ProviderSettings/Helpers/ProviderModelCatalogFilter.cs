using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.ProviderSettings.Models;

namespace ChangeLens.Core.ProviderSettings.Helpers;

/// <summary>
///     Filters provider catalog records to the models that can serve ChangeLens analysis requests.
/// </summary>
public static class ProviderModelCatalogFilter
{
    /// <summary>
    ///     Filters catalog records by text modality, structured-output compatibility, and shared limit rules.
    /// </summary>
    /// <param name="models">The catalog records to filter. Cannot be <see langword="null" />.</param>
    /// <param name="binderOptions">The configured evidence binder budget. Cannot be <see langword="null" />.</param>
    /// <returns>The compatible records and the identifiers dropped for a capability incompatibility.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="models" /> is <see langword="null" />.
    ///     -or-
    ///     <paramref name="binderOptions" /> is <see langword="null" />.
    /// </exception>
    public static ProviderModelCatalogFilterResult Filter(
        IEnumerable<CatalogModel> models,
        EvidenceBinderOptions binderOptions)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(binderOptions);

        var compatibleModels = new List<CatalogModel>();
        var incompatibleIdentifiers = new List<string>();
        foreach (var model in models)
        {
            if (!ProviderModelValidator.IsValidModelIdentifier(model.Identifier))
            {
                continue;
            }

            if (IsCapabilityIncompatible(model))
            {
                incompatibleIdentifiers.Add(model.Identifier);
                continue;
            }

            var limits = ProviderModelValidator.ValidateLimits(
                model.ContextWindowTokens,
                model.MaxOutputTokens,
                model.InputLimitTokens,
                binderOptions);
            if (limits.IsSuccess)
            {
                compatibleModels.Add(model);
            }
        }

        return new ProviderModelCatalogFilterResult(compatibleModels, incompatibleIdentifiers);
    }

    private static bool IsCapabilityIncompatible(CatalogModel model) =>
        !model.InputModalities.Contains("text", StringComparer.Ordinal)
        || !model.OutputModalities.Contains("text", StringComparer.Ordinal)
        || model.StructuredOutput == false;
}
