namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents the outcome of filtering provider catalog records.
/// </summary>
/// <param name="CompatibleModels">The records that remain eligible for presentation. Cannot be <see langword="null" />.</param>
/// <param name="IncompatibleIdentifiers">
///     The identifiers dropped for a capability incompatibility. Cannot be <see langword="null" />.
/// </param>
public sealed record ProviderModelCatalogFilterResult(
    IReadOnlyList<CatalogModel> CompatibleModels,
    IReadOnlyList<string> IncompatibleIdentifiers);
