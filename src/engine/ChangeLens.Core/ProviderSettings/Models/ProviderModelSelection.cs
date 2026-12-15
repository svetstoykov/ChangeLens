namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents the provider, model identifier, and declared limits selected for validation.
/// </summary>
/// <param name="Provider">The ChangeLens provider identifier. Cannot be <see langword="null" />.</param>
/// <param name="Model">The model identifier. Cannot be <see langword="null" />.</param>
/// <param name="ContextWindowTokens">The declared context-window size in tokens.</param>
/// <param name="MaxOutputTokens">The declared maximum output-token count.</param>
/// <param name="InputLimitTokens">The optional declared input-token ceiling.</param>
public sealed record ProviderModelSelection(
    string Provider,
    string Model,
    int ContextWindowTokens,
    int MaxOutputTokens,
    int? InputLimitTokens = null);
