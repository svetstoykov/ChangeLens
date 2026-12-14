using System.Text.Json.Serialization;

namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents the parameters for listing bundled provider models.
/// </summary>
internal sealed class ProviderSettingsModelsParameters
{
    /// <summary>Gets the ChangeLens provider identifier.</summary>
    [JsonRequired]
    public string Provider { get; init; } = null!;
}
