using System.Text.Json.Serialization;

namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents the requested API-key handling for a provider profile save.
/// </summary>
internal sealed class ProviderSettingsKeyParameters
{
    /// <summary>Gets the key mode: <c>reuse</c> or <c>replace</c>.</summary>
    [JsonRequired]
    public string Mode { get; init; } = null!;

    /// <summary>Gets the replacement API key, or <see langword="null" /> when the mode reuses the stored key.</summary>
    public string? ApiKey { get; init; }
}
