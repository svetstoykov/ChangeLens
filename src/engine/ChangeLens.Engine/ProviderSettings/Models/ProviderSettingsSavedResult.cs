namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents a successfully saved provider profile.
/// </summary>
/// <param name="State">The stable state discriminator.</param>
/// <param name="Profile">The saved profile summary.</param>
internal sealed record ProviderSettingsSavedResult(string State, ProviderProfileSummary Profile);
