using System.Text.Json.Serialization;
using ChangeLens.Core.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents the structured JSON response format requested from an OpenAI-compatible provider.
/// </summary>
/// <param name="Type">The response format type, such as <c>json_object</c>.</param>
internal sealed record OpenAiCompatibleResponseFormat(
    [property: JsonPropertyName(ModelCompletionResponseFormatConstants.TypePropertyName)] string Type);
