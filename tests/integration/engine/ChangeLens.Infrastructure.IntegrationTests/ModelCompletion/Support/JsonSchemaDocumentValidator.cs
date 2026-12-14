using System.Text.Json;

namespace ChangeLens.Infrastructure.IntegrationTests.ModelCompletion.Support;

/// <summary>
///     Validates a JSON document against the small JSON Schema subset the completion schemas use.
/// </summary>
/// <remarks>
///     The completion schemas use only <c>type</c>, <c>enum</c>, <c>properties</c>, <c>required</c>,
///     <c>additionalProperties</c>, and <c>items</c>, so the validator deliberately rejects nothing else.
/// </remarks>
internal static class JsonSchemaDocumentValidator
{
    /// <summary>
    ///     Returns whether the document satisfies the schema.
    /// </summary>
    /// <param name="schemaJson">The JSON Schema text. Cannot be <see langword="null" />.</param>
    /// <param name="documentJson">The JSON document text. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the document is valid.</returns>
    internal static bool IsValid(string schemaJson, string documentJson)
    {
        using var schema = JsonDocument.Parse(schemaJson);
        using var document = JsonDocument.Parse(documentJson);
        return Validate(schema.RootElement, document.RootElement);
    }

    /// <summary>
    ///     Returns whether every object declared by the schema forbids additional properties.
    /// </summary>
    /// <param name="schemaJson">The JSON Schema text. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when every declared object sets <c>additionalProperties</c> to <see langword="false" />.</returns>
    internal static bool AllObjectsForbidAdditionalProperties(string schemaJson)
    {
        using var schema = JsonDocument.Parse(schemaJson);
        return AllObjectsForbidAdditionalProperties(schema.RootElement);
    }

    private static bool Validate(JsonElement schema, JsonElement document)
    {
        if (schema.TryGetProperty("type", out var type) && !MatchesType(type, document))
        {
            return false;
        }

        if (schema.TryGetProperty("enum", out var allowed)
            && !allowed.EnumerateArray().Any(candidate => JsonEqual(candidate, document)))
        {
            return false;
        }

        if (schema.TryGetProperty("properties", out var properties) && document.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in properties.EnumerateObject())
            {
                if (document.TryGetProperty(property.Name, out var value) && !Validate(property.Value, value))
                {
                    return false;
                }
            }
        }

        if (schema.TryGetProperty("required", out var required) && document.ValueKind == JsonValueKind.Object)
        {
            if (required.EnumerateArray().Any(name => !document.TryGetProperty(name.GetString()!, out _)))
            {
                return false;
            }
        }

        if (schema.TryGetProperty("additionalProperties", out var additional)
            && additional.ValueKind == JsonValueKind.False
            && document.ValueKind == JsonValueKind.Object)
        {
            var declared = properties.ValueKind == JsonValueKind.Object
                ? properties.EnumerateObject().Select(property => property.Name).ToHashSet(StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            if (document.EnumerateObject().Any(property => !declared.Contains(property.Name)))
            {
                return false;
            }
        }

        if (schema.TryGetProperty("items", out var items) && document.ValueKind == JsonValueKind.Array)
        {
            if (document.EnumerateArray().Any(item => !Validate(items, item)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool AllObjectsForbidAdditionalProperties(JsonElement schema)
    {
        if (schema.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var declaresObject = (schema.TryGetProperty("type", out var type) && DeclaresObject(type))
            || schema.TryGetProperty("properties", out _);
        if (declaresObject
            && (!schema.TryGetProperty("additionalProperties", out var additional)
                || additional.ValueKind != JsonValueKind.False))
        {
            return false;
        }

        if (schema.TryGetProperty("properties", out var properties)
            && properties.EnumerateObject().Any(property => !AllObjectsForbidAdditionalProperties(property.Value)))
        {
            return false;
        }

        return !schema.TryGetProperty("items", out var items) || AllObjectsForbidAdditionalProperties(items);
    }

    private static bool DeclaresObject(JsonElement type)
    {
        if (type.ValueKind == JsonValueKind.String)
        {
            return type.GetString() == "object";
        }

        return type.ValueKind == JsonValueKind.Array
            && type.EnumerateArray().Any(candidate => candidate.GetString() == "object");
    }

    private static bool MatchesType(JsonElement type, JsonElement document)
    {
        if (type.ValueKind == JsonValueKind.Array)
        {
            return type.EnumerateArray().Any(candidate => MatchesTypeName(candidate.GetString()!, document));
        }

        return type.ValueKind == JsonValueKind.String && MatchesTypeName(type.GetString()!, document);
    }

    private static bool MatchesTypeName(string type, JsonElement document) => type switch
    {
        "object" => document.ValueKind == JsonValueKind.Object,
        "array" => document.ValueKind == JsonValueKind.Array,
        "string" => document.ValueKind == JsonValueKind.String,
        "boolean" => document.ValueKind is JsonValueKind.True or JsonValueKind.False,
        "integer" => document.ValueKind == JsonValueKind.Number && document.TryGetInt64(out _),
        "number" => document.ValueKind == JsonValueKind.Number,
        "null" => document.ValueKind == JsonValueKind.Null,
        _ => false,
    };

    private static bool JsonEqual(JsonElement left, JsonElement right) => left.ValueKind == right.ValueKind
        && (left.ValueKind switch
        {
            JsonValueKind.String => left.GetString() == right.GetString(),
            JsonValueKind.Number => left.GetDecimal() == right.GetDecimal(),
            JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null => true,
            _ => left.GetRawText() == right.GetRawText(),
        });
}
