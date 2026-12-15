namespace ChangeLens.Infrastructure.ModelCompletion.Constants;

/// <summary>
///     Defines the fixed destinations and transport values for the supported model completion providers.
/// </summary>
internal static class ModelCompletionRouteConstants
{
    /// <summary>
    ///     The Chat Completions path appended once to a route's base address.
    /// </summary>
    internal const string ChatCompletionsPath = "/chat/completions";

    /// <summary>
    ///     The OpenRouter base address.
    /// </summary>
    internal const string OpenRouterBaseAddress = "https://openrouter.ai/api/v1";

    /// <summary>
    ///     The OpenAI base address.
    /// </summary>
    internal const string OpenAiBaseAddress = "https://api.openai.com/v1";

    /// <summary>
    ///     The Gemini OpenAI-compatible base address.
    /// </summary>
    internal const string GeminiBaseAddress = "https://generativelanguage.googleapis.com/v1beta/openai";

    /// <summary>
    ///     The DeepSeek base address.
    /// </summary>
    internal const string DeepSeekBaseAddress = "https://api.deepseek.com/v1";

    /// <summary>
    ///     The OpenCode base address.
    /// </summary>
    internal const string OpenCodeBaseAddress = "https://opencode.ai/inference/openai/v1";

    /// <summary>
    ///     The Anthropic base address.
    /// </summary>
    internal const string AnthropicBaseAddress = "https://api.anthropic.com/v1";

    /// <summary>
    ///     The local provider base address format for a loopback port.
    /// </summary>
    internal const string LocalBaseAddressFormat = "http://127.0.0.1:{0}/v1";

    /// <summary>
    ///     The named HTTP client that sends local provider requests without a proxy or redirects.
    /// </summary>
    internal const string LocalHttpClientName = "ChangeLens.ModelCompletion.Local";
}
