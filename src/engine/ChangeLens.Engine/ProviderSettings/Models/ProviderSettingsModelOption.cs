using System.Text.Json.Serialization;

namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents one selectable bundled model and its declared limits.
/// </summary>
/// <param name="Id">The exact provider model identifier.</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="ContextWindowTokens">The declared context-window size in tokens.</param>
/// <param name="MaxOutputTokens">The declared maximum output-token count.</param>
/// <param name="InputLimitTokens">The optional declared input-token limit.</param>
internal sealed record ProviderSettingsModelOption(
    string Id,
    string DisplayName,
    int ContextWindowTokens,
    int MaxOutputTokens,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? InputLimitTokens);
