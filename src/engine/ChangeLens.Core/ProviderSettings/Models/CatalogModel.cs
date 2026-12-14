namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents one model record in the bundled provider catalog.
/// </summary>
/// <remarks>
///     The record keeps only the serving provider, model identity, display name, modalities, structured-output capability,
///     and token limits. The structured-output value is <see langword="null" /> when the source omits the flag.
/// </remarks>
/// <param name="Provider">The ChangeLens provider identifier. Cannot be <see langword="null" />.</param>
/// <param name="Identifier">The serving provider's exact model identifier. Cannot be <see langword="null" />.</param>
/// <param name="DisplayName">The display name. Cannot be <see langword="null" />.</param>
/// <param name="InputModalities">The accepted input modalities. Cannot be <see langword="null" />.</param>
/// <param name="OutputModalities">The produced output modalities. Cannot be <see langword="null" />.</param>
/// <param name="StructuredOutput">
///     <see langword="true" /> when the source declares structured output; <see langword="false" /> when it declares an
///     incompatibility; <see langword="null" /> when the source omits the flag.
/// </param>
/// <param name="ContextWindowTokens">The context-window size in tokens.</param>
/// <param name="MaxOutputTokens">The maximum output-token count.</param>
/// <param name="InputLimitTokens">The optional separate input-token ceiling.</param>
public sealed record CatalogModel(
    string Provider,
    string Identifier,
    string DisplayName,
    IReadOnlyList<string> InputModalities,
    IReadOnlyList<string> OutputModalities,
    bool? StructuredOutput,
    int ContextWindowTokens,
    int MaxOutputTokens,
    int? InputLimitTokens = null);
