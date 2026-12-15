namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents a removed provider profile.
/// </summary>
/// <param name="State">The stable state discriminator.</param>
internal sealed record ProviderSettingsRemovedResult(string State);
