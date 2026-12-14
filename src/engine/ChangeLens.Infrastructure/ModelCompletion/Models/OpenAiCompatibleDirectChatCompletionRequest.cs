using System.Text.Json.Serialization;
using ChangeLens.Infrastructure.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents the JSON body sent to a direct OpenAI-compatible route that supports exactly one output-cap field.
/// </summary>
/// <remarks>
///     At most one cap field is populated. Null members are omitted during serialization, so each request carries one cap.
/// </remarks>
/// <param name="Model">The provider model slug to request.</param>
/// <param name="Messages">The system and user messages, in order.</param>
/// <param name="MaximumCompletionTokens">The cap sent as <c>max_completion_tokens</c>, or <see langword="null" /> to omit it.</param>
/// <param name="MaximumTokens">The cap sent as <c>max_tokens</c>, or <see langword="null" /> to omit it.</param>
/// <param name="ResponseFormat">The requested JSON response format.</param>
internal sealed record OpenAiCompatibleDirectChatCompletionRequest(
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.ModelProperty)] string Model,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.MessagesProperty)]
    IReadOnlyList<OpenAiCompatibleChatMessage> Messages,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.MaximumCompletionTokensProperty)]
    int? MaximumCompletionTokens,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.MaximumTokensProperty)] int? MaximumTokens,
    [property: JsonPropertyName(OpenAiCompatibleRequestConstants.ResponseFormatProperty)]
    OpenAiCompatibleResponseFormat ResponseFormat);
