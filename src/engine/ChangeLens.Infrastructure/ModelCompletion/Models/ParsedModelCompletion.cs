namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Holds the parsed completion envelope before the adapter adds its measured latency.
/// </summary>
/// <remarks>
///     <see cref="Text" /> is <see langword="null" /> or blank when the reply carried no usable content. The identifier fields hold
///     only short, plain identifiers and are <see langword="null" /> when the envelope omits them or carries anything else.
/// </remarks>
/// <param name="Model">The provider model slug that produced the completion.</param>
/// <param name="Text">The completion text, or <see langword="null" /> when the reply carried none.</param>
/// <param name="InputTokens">The reported input-token count, or <see langword="null" /> when absent.</param>
/// <param name="OutputTokens">The reported output-token count, or <see langword="null" /> when absent.</param>
/// <param name="CachedInputTokens">The reported cached-input-token count, or <see langword="null" /> when absent.</param>
/// <param name="ReasoningTokens">The reported reasoning-token count, or <see langword="null" /> when absent.</param>
/// <param name="FinishReason">The first choice's finish reason, or <see langword="null" /> when absent or not a plain identifier.</param>
/// <param name="Upstream">The upstream provider that served the reply, or <see langword="null" /> when absent or not a plain identifier.</param>
/// <param name="GenerationId">The provider generation id, or <see langword="null" /> when absent or not a plain identifier.</param>
/// <param name="ReasoningCharacters">The length of the reasoning text the reply carried, or zero when it carried none.</param>
internal sealed record ParsedModelCompletion(
    string Model,
    string? Text,
    int? InputTokens,
    int? OutputTokens,
    int? CachedInputTokens,
    int? ReasoningTokens,
    string? FinishReason,
    string? Upstream,
    string? GenerationId,
    int ReasoningCharacters);
