namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Holds the parsed Anthropic Messages reply before the adapter adds its measured latency.
/// </summary>
/// <param name="Model">The provider model slug that produced the completion.</param>
/// <param name="Text">The concatenated text blocks, or <see langword="null" /> when the reply carried none.</param>
/// <param name="InputTokens">The reported input-token count, or <see langword="null" /> when absent.</param>
/// <param name="OutputTokens">The reported output-token count, or <see langword="null" /> when absent.</param>
/// <param name="CachedInputTokens">The reported cached-input-token count, or <see langword="null" /> when absent.</param>
/// <param name="StopReason">The reply stop reason, or <see langword="null" /> when absent or not a plain identifier.</param>
internal sealed record ParsedAnthropicMessagesCompletion(
    string Model,
    string? Text,
    int? InputTokens,
    int? OutputTokens,
    int? CachedInputTokens,
    string? StopReason);
