namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents the complete bundled provider model catalog.
/// </summary>
/// <remarks>
///     <see cref="Models" /> holds only models that passed the catalog filter. <see cref="IncompatibleIdentifiers" /> holds
///     the identifiers dropped for a capability incompatibility so manual entry cannot reintroduce them.
/// </remarks>
/// <param name="Version">The catalog schema version.</param>
/// <param name="Source">The catalog source address. Cannot be <see langword="null" />.</param>
/// <param name="RetrievedAt">The UTC date on which the snapshot was retrieved.</param>
/// <param name="Models">The filtered model records. Cannot be <see langword="null" />.</param>
/// <param name="IncompatibleIdentifiers">
///     The capability-incompatible identifiers keyed by provider. Cannot be <see langword="null" />.
/// </param>
public sealed record ProviderModelCatalogSnapshot(
    int Version,
    string Source,
    DateOnly RetrievedAt,
    IReadOnlyList<CatalogModel> Models,
    IReadOnlyDictionary<string, IReadOnlyList<string>> IncompatibleIdentifiers);
