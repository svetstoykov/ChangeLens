namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents one selectable model and its effective token limits.
/// </summary>
/// <param name="Identifier">The exact model identifier. Cannot be <see langword="null" />.</param>
/// <param name="DisplayName">The display name. Cannot be <see langword="null" />.</param>
/// <param name="ContextWindowTokens">The context-window size in tokens.</param>
/// <param name="MaxOutputTokens">The maximum output-token count.</param>
/// <param name="InputLimitTokens">The optional separate input-token ceiling.</param>
public sealed record ProviderModelOption(
    string Identifier,
    string DisplayName,
    int ContextWindowTokens,
    int MaxOutputTokens,
    int? InputLimitTokens = null);
