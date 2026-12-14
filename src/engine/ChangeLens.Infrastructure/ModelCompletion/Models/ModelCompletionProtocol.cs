namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Defines the request protocol a fixed provider route uses.
/// </summary>
internal enum ModelCompletionProtocol
{
    /// <summary>
    ///     The OpenAI-compatible chat-completions protocol.
    /// </summary>
    ChatCompletions,

    /// <summary>
    ///     The Anthropic Messages protocol.
    /// </summary>
    AnthropicMessages,
}
