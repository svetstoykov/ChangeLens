using System.Text.Json;
using System.Text.Json.Serialization;
using ChangeLens.Infrastructure.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents the requested structured-output format in an Anthropic Messages request.
/// </summary>
/// <param name="Type">The format type, <c>json_schema</c>.</param>
/// <param name="Schema">The JSON schema the reply must satisfy.</param>
internal sealed record AnthropicMessagesOutputFormat(
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.FormatTypeProperty)] string Type,
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.SchemaProperty)] JsonElement Schema);
