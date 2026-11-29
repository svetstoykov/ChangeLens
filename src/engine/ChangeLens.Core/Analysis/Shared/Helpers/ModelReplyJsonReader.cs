using System.Text.Json;
using ChangeLens.Core.ModelCompletion.Constants;

namespace ChangeLens.Core.Analysis.Shared.Helpers;

/// <summary>
///     Reads typed property values from model reply JSON elements for the strict curator, reviewer, and checker parsers.
/// </summary>
internal static class ModelReplyJsonReader
{
    /// <summary>
    ///     Reads a required string property.
    /// </summary>
    /// <param name="parent">The object element that owns the property.</param>
    /// <param name="name">The property name. Cannot be <see langword="null" />.</param>
    /// <param name="value">The string value, or an empty string when the property is missing or not a string.</param>
    /// <returns><see langword="true" /> when the property exists and is a JSON string.</returns>
    internal static bool TryGetString(JsonElement parent, string name, out string value)
    {
        value = string.Empty;
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString()!;
        return true;
    }

    /// <summary>
    ///     Reads an optional string property that may be missing or null.
    /// </summary>
    /// <param name="parent">The object element that owns the property.</param>
    /// <param name="name">The property name. Cannot be <see langword="null" />.</param>
    /// <param name="value">The string value, or <see langword="null" /> when the property is missing or null.</param>
    /// <returns><see langword="true" /> when the property is missing, null, or a JSON string.</returns>
    internal static bool TryGetOptionalString(JsonElement parent, string name, out string? value)
    {
        value = null;
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString();
        return true;
    }

    /// <summary>
    ///     Reads a required array property whose items are all strings.
    /// </summary>
    /// <param name="parent">The object element that owns the property.</param>
    /// <param name="name">The property name. Cannot be <see langword="null" />.</param>
    /// <param name="values">The string items, or an empty list when the property is not a string array.</param>
    /// <returns><see langword="true" /> when the property exists and is an array of JSON strings.</returns>
    internal static bool TryGetStringArray(JsonElement parent, string name, out IReadOnlyList<string> values)
    {
        values = Array.Empty<string>();
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var parsed = new List<string>();
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            parsed.Add(item.GetString()!);
        }

        values = parsed;
        return true;
    }

    /// <summary>
    ///     Reads a required 32-bit integer property.
    /// </summary>
    /// <param name="parent">The object element that owns the property.</param>
    /// <param name="name">The property name. Cannot be <see langword="null" />.</param>
    /// <param name="value">The integer value, or zero when the property is missing or not a 32-bit integer.</param>
    /// <returns><see langword="true" /> when the property exists and is a JSON number that fits a 32-bit integer.</returns>
    internal static bool TryGetInt32(JsonElement parent, string name, out int value)
    {
        value = 0;
        return parent.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out value);
    }

    /// <summary>
    ///     Determines whether a property is the <c>{"type":"json_object"}</c> discriminator that some OpenAI-compatible
    ///     upstreams echo from <c>response_format</c> onto the top-level reply object.
    /// </summary>
    /// <param name="property">The property to inspect.</param>
    /// <returns><see langword="true" /> when the property is the echoed response-format discriminator.</returns>
    internal static bool IsEchoedResponseFormatProperty(JsonProperty property) =>
        string.Equals(property.Name, ModelCompletionResponseFormatConstants.TypePropertyName, StringComparison.Ordinal)
        && property.Value.ValueKind == JsonValueKind.String
        && string.Equals(property.Value.GetString(), ModelCompletionResponseFormatConstants.JsonObjectType, StringComparison.Ordinal);
}
