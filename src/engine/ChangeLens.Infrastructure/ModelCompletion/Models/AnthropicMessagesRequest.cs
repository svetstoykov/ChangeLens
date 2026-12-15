using System.Text.Json;
using System.Text.Json.Serialization;
using ChangeLens.Infrastructure.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents the JSON request body sent to the Anthropic Messages endpoint.
/// </summary>
/// <param name="Model">The provider model slug to request.</param>
/// <param name="SystemMessage">The top-level system instruction.</param>
/// <param name="Messages">The user messages, in order.</param>
/// <param name="MaximumTokens">The maximum number of output tokens the provider may generate.</param>
/// <param name="OutputConfig">The structured-output configuration.</param>
internal sealed record AnthropicMessagesRequest(
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.ModelProperty)] string Model,
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.SystemProperty)] string SystemMessage,
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.MessagesProperty)]
    IReadOnlyList<AnthropicMessagesMessage> Messages,
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.MaximumTokensProperty)] int MaximumTokens,
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.OutputConfigProperty)]
    AnthropicMessagesOutputConfig OutputConfig);
