using System.Text.Json.Serialization;

namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents the parameters for removing the saved provider profile.
/// </summary>
internal sealed class ProviderSettingsRemoveParameters
{
    /// <summary>Gets the revision the caller last observed.</summary>
    [JsonRequired]
    public string ExpectedRevision { get; init; } = null!;
}
