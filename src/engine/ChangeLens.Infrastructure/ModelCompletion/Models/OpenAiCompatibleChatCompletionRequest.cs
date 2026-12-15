using System.Text.Json.Serialization;
using ChangeLens.Infrastructure.ModelCompletion.Constants;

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
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.ModelProperty)] string Model,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.MessagesProperty)]
    IReadOnlyList<OpenAiCompatibleChatMessage> Messages,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.MaximumCompletionTokensProperty)]
    int MaximumOutputTokens,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.ResponseFormatProperty)]
    OpenAiCompatibleResponseFormat ResponseFormat,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.TemperatureProperty)] double? Temperature,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.ReasoningEffortProperty)] string? ReasoningEffort,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.ProviderProperty)]
    OpenRouterProviderPreferences? Provider);
