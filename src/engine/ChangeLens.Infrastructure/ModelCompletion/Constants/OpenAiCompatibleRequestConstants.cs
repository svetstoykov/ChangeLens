namespace ChangeLens.Infrastructure.ModelCompletion.Constants;

/// <summary>
///     Defines the JSON members of an OpenAI-compatible chat-completions request.
/// </summary>
internal static class OpenAiCompatibleRequestConstants
{
    /// <summary>
    ///     The model member.
    /// </summary>
    internal const string ModelProperty = "model";

    /// <summary>
    ///     The messages member.
    /// </summary>
    internal const string MessagesProperty = "messages";

    /// <summary>
    ///     The output-cap member used by OpenAI and OpenRouter.
    /// </summary>
    internal const string MaximumCompletionTokensProperty = "max_completion_tokens";

    /// <summary>
    ///     The output-cap member used by the remaining OpenAI-compatible routes.
    /// </summary>
    internal const string MaximumTokensProperty = "max_tokens";

    /// <summary>
    ///     The response-format member.
    /// </summary>
    internal const string ResponseFormatProperty = "response_format";

    /// <summary>
    ///     The sampling-temperature member.
    /// </summary>
    internal const string TemperatureProperty = "temperature";

    /// <summary>
    ///     The reasoning-effort member.
    /// </summary>
    internal const string ReasoningEffortProperty = "reasoning_effort";

    /// <summary>
    ///     The OpenRouter provider-preferences member.
    /// </summary>
    internal const string ProviderProperty = "provider";

    /// <summary>
    ///     The system message role.
    /// </summary>
    internal const string SystemRole = "system";

    /// <summary>
    ///     The user message role.
    /// </summary>
    internal const string UserRole = "user";
}
