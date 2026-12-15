namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents the bundled models for one provider.
/// </summary>
/// <param name="Models">The selectable models ordered by display name.</param>
/// <param name="ManualEntryAllowed">Whether the provider accepts a model identifier outside the bundled catalog.</param>
internal sealed record ProviderSettingsModelsResult(
    IReadOnlyList<ProviderSettingsModelOption> Models,
    bool ManualEntryAllowed);
