using System.Text.Json.Serialization;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents one message in an OpenAI-compatible chat-completions request.
/// </summary>
/// <param name="Role">The message role, such as <c>system</c> or <c>user</c>.</param>
/// <param name="Content">The message text.</param>
internal sealed record OpenAiCompatibleChatMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string Content);
