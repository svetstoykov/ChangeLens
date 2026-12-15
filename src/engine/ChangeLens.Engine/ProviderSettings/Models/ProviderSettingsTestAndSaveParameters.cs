using System.Text.Json.Serialization;

namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents the parameters for testing and saving one provider profile.
/// </summary>
internal sealed class ProviderSettingsTestAndSaveParameters
{
    /// <summary>Gets the revision the caller last observed, or <see langword="null" /> for first setup.</summary>
    [JsonRequired]
    public string? ExpectedRevision { get; init; }

    /// <summary>Gets the fresh revision the caller proposes for the saved profile.</summary>
    [JsonRequired]
    public string ProposedRevision { get; init; } = null!;

    /// <summary>Gets the provider identifier.</summary>
    [JsonRequired]
    public string Provider { get; init; } = null!;

    /// <summary>Gets the provider connection identifier.</summary>
    [JsonRequired]
    public string Connection { get; init; } = null!;

    /// <summary>Gets the selected model identifier.</summary>
    [JsonRequired]
    public string Model { get; init; } = null!;

    /// <summary>Gets the declared context-window size in tokens.</summary>
    [JsonRequired]
    public int ContextWindowTokens { get; init; }

    /// <summary>Gets the declared maximum output-token count.</summary>
    [JsonRequired]
    public int MaxOutputTokens { get; init; }

    /// <summary>Gets the optional declared input-token limit.</summary>
    public int? InputLimitTokens { get; init; }

    /// <summary>Gets the optional local provider port.</summary>
    public int? Port { get; init; }

    /// <summary>Gets the requested API-key handling, or <see langword="null" /> for a local connection.</summary>
    public ProviderSettingsKeyParameters? Key { get; init; }
}
