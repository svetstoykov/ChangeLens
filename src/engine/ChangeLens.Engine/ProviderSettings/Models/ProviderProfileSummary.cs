using System.Text.Json.Serialization;

namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents the key-free summary of one saved provider profile.
/// </summary>
/// <param name="Revision">The opaque caller-supplied profile revision.</param>
/// <param name="Provider">The provider identifier.</param>
/// <param name="Connection">The provider connection identifier.</param>
/// <param name="Model">The selected model identifier.</param>
/// <param name="ContextWindowTokens">The declared context-window size in tokens.</param>
/// <param name="MaxOutputTokens">The declared maximum output-token count.</param>
/// <param name="InputLimitTokens">The optional declared input-token limit.</param>
/// <param name="Port">The optional local provider port.</param>
/// <param name="KeySaved">Whether a provider API key is stored.</param>
/// <param name="Destination">The fixed provider base address.</param>
internal sealed record ProviderProfileSummary(
    string Revision,
    string Provider,
    string Connection,
    string Model,
    int ContextWindowTokens,
    int MaxOutputTokens,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? InputLimitTokens,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Port,
    bool KeySaved,
    string Destination);
