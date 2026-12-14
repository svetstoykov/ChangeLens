namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents the selectable models for one provider.
/// </summary>
/// <param name="Models">The models ordered by display name. Cannot be <see langword="null" />.</param>
/// <param name="AllowsManualEntry">A value indicating whether the provider accepts a model identifier outside the catalog.</param>
public sealed record ProviderModelList(IReadOnlyList<ProviderModelOption> Models, bool AllowsManualEntry);
