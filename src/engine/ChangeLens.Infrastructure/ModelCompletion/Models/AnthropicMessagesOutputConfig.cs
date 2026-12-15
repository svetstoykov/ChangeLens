using System.Text.Json.Serialization;
using ChangeLens.Infrastructure.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents the structured-output configuration in an Anthropic Messages request.
/// </summary>
/// <param name="Format">The requested output format.</param>
internal sealed record AnthropicMessagesOutputConfig(
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.FormatProperty)]
    AnthropicMessagesOutputFormat Format);
