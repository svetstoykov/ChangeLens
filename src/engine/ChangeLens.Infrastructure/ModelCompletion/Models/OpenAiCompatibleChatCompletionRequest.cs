using System.Text.Json.Serialization;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents the JSON request body sent to an OpenAI-compatible chat-completions endpoint.
/// </summary>
/// <param name="Model">The provider model slug to request.</param>
/// <param name="Messages">The system and user messages, in order.</param>
/// <param name="MaximumOutputTokens">The maximum number of completion tokens the provider may generate.</param>
/// <param name="ResponseFormat">The requested JSON response format.</param>
/// <param name="Temperature">The sampling temperature, or <see langword="null" /> to omit it.</param>
/// <param name="ReasoningEffort">The requested reasoning effort, or <see langword="null" /> to omit it.</param>
/// <param name="Provider">The OpenRouter provider routing preferences, or <see langword="null" /> to omit them.</param>
internal sealed record OpenAiCompatibleChatCompletionRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("messages")] IReadOnlyList<OpenAiCompatibleChatMessage> Messages,
    [property: JsonPropertyName("max_completion_tokens")] int MaximumOutputTokens,
    [property: JsonPropertyName("response_format")] OpenAiCompatibleResponseFormat ResponseFormat,
    [property: JsonPropertyName("temperature")] double? Temperature,
    [property: JsonPropertyName("reasoning_effort")] string? ReasoningEffort,
    [property: JsonPropertyName("provider")] OpenRouterProviderPreferences? Provider);
