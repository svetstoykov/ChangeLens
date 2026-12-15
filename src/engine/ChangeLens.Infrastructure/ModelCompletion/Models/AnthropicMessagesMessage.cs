using System.Text.Json.Serialization;
using ChangeLens.Infrastructure.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents one message in an Anthropic Messages request.
/// </summary>
/// <param name="Role">The message role, such as <c>user</c>.</param>
/// <param name="Content">The message text.</param>
internal sealed record AnthropicMessagesMessage(
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.RoleProperty)] string Role,
    [property: JsonPropertyName(AnthropicMessagesRequestConstants.ContentProperty)] string Content);
