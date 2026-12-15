using System.Globalization;
using System.Text.Json;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.ProviderSettings.Constants;

namespace ChangeLens.Infrastructure.ProviderSettings.Helpers;

/// <summary>
///     Reads the strict version 1 provider model catalog document.
/// </summary>
/// <remarks>
///     The reader keeps only the fields the catalog contract defines. It drops a malformed model record and fails the whole
///     document when its identity, source, retrieval date, or provider grouping is invalid.
/// </remarks>
internal static class ProviderModelCatalogJson
{
    /// <summary>
    ///     Reads one provider model catalog snapshot from its serialized JSON bytes.
    /// </summary>
    /// <param name="content">The serialized catalog bytes.</param>
    /// <returns>
    ///     A successful result containing the snapshot when the document is readable; otherwise, an unprocessable-input
    ///     failure that carries no catalog content.
    /// </returns>
    internal static Result<ProviderModelCatalogSnapshot> Read(ReadOnlyMemory<byte> content)
    {
        if (content.Length == 0 || content.Length > ProviderModelCatalogConstants.MaximumCatalogBytes)
        {
            return Unreadable();
        }

        try
        {
            using var document = JsonDocument.Parse(content, new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 8,
            });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !TryReadVersion(root, out var version)
                || !TryReadSource(root, out var source)
                || !TryReadRetrievedAt(root, out var retrievedAt)
                || !TryReadModels(root, out var models)
                || !TryReadIncompatibleIdentifiers(root, out var incompatibleIdentifiers))
            {
                return Unreadable();
            }

            return Result.Success(
                new ProviderModelCatalogSnapshot(version, source, retrievedAt, models, incompatibleIdentifiers));
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or ArgumentException)
        {
            return Unreadable();
        }
    }

    private static bool TryReadVersion(JsonElement root, out int version)
    {
        version = 0;
        return root.TryGetProperty(ProviderModelCatalogConstants.VersionProperty, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out version)
            && version == ProviderSettingsConstants.CurrentCatalogVersion;
    }

    private static bool TryReadSource(JsonElement root, out string source)
    {
        source = string.Empty;
        if (!root.TryGetProperty(ProviderModelCatalogConstants.SourceProperty, out var element)
            || element.ValueKind != JsonValueKind.String
            || element.GetString() is not { } parsed
            || !string.Equals(parsed, ProviderSettingsConstants.CatalogSource, StringComparison.Ordinal))
        {
            return false;
        }

        source = parsed;
        return true;
    }

    private static bool TryReadRetrievedAt(JsonElement root, out DateOnly retrievedAt)
    {
        retrievedAt = default;
        return root.TryGetProperty(ProviderModelCatalogConstants.RetrievedAtProperty, out var element)
            && element.ValueKind == JsonValueKind.String
            && DateOnly.TryParseExact(
                element.GetString(),
                ProviderModelCatalogConstants.RetrievedAtFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out retrievedAt);
    }

    private static bool TryReadModels(JsonElement root, out IReadOnlyList<CatalogModel> models)
    {
        models = [];
        if (!root.TryGetProperty(ProviderModelCatalogConstants.ProvidersProperty, out var providers)
            || providers.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var seenProviders = new HashSet<string>(StringComparer.Ordinal);
        var readModels = new List<CatalogModel>();
        foreach (var provider in providers.EnumerateObject())
        {
            if (!ProviderSettingsConstants.CatalogProviders.Contains(provider.Name)
                || !seenProviders.Add(provider.Name)
                || provider.Value.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var model in provider.Value.EnumerateArray())
            {
                if (TryReadModel(model, provider.Name, out var catalogModel))
                {
                    readModels.Add(catalogModel);
                }
            }
        }

        models = readModels;
        return true;
    }

    private static bool TryReadModel(JsonElement element, string provider, out CatalogModel model)
    {
        model = null!;
        if (element.ValueKind != JsonValueKind.Object
            || !TryReadRequiredString(element, ProviderModelCatalogConstants.IdentifierProperty, out var identifier)
            || !ProviderModelValidator.IsValidModelIdentifier(identifier)
            || !TryReadRequiredString(element, ProviderModelCatalogConstants.DisplayNameProperty, out var displayName)
            || !TryReadStringArray(element, ProviderModelCatalogConstants.InputModalitiesProperty, out var inputModalities)
            || !TryReadStringArray(element, ProviderModelCatalogConstants.OutputModalitiesProperty, out var outputModalities)
            || !TryReadOptionalBoolean(element, ProviderModelCatalogConstants.StructuredOutputProperty, out var structuredOutput)
            || !TryReadRequiredInt32(element, ProviderModelCatalogConstants.ContextWindowTokensProperty, out var contextWindowTokens)
            || !TryReadRequiredInt32(element, ProviderModelCatalogConstants.MaxOutputTokensProperty, out var maxOutputTokens)
            || !TryReadOptionalInt32(element, ProviderModelCatalogConstants.InputLimitTokensProperty, out var inputLimitTokens))
        {
            return false;
        }

        model = new CatalogModel(
            provider,
            identifier,
            displayName,
            inputModalities,
            outputModalities,
            structuredOutput,
            contextWindowTokens,
            maxOutputTokens,
            inputLimitTokens);
        return true;
    }

    private static bool TryReadIncompatibleIdentifiers(
        JsonElement root,
        out IReadOnlyDictionary<string, IReadOnlyList<string>> incompatibleIdentifiers)
    {
        incompatibleIdentifiers = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        if (!root.TryGetProperty(ProviderModelCatalogConstants.IncompatibleModelsProperty, out var element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var seenProviders = new HashSet<string>(StringComparer.Ordinal);
        var readIdentifiers = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var provider in element.EnumerateObject())
        {
            if (!ProviderSettingsConstants.CatalogProviders.Contains(provider.Name)
                || !seenProviders.Add(provider.Name)
                || !TryReadStringArray(provider.Value, out var identifiers)
                || identifiers.Any(identifier => !ProviderModelValidator.IsValidModelIdentifier(identifier)))
            {
                return false;
            }

            readIdentifiers[provider.Name] = identifiers;
        }

        incompatibleIdentifiers = readIdentifiers;
        return true;
    }

    private static bool TryReadRequiredString(JsonElement element, string propertyName, out string value)
    {
        value = string.Empty;
        if (!element.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.String
            || property.GetString() is not { Length: > 0 } parsed)
        {
            return false;
        }

        value = parsed;
        return true;
    }

    private static bool TryReadRequiredInt32(JsonElement element, string propertyName, out int value)
    {
        value = 0;
        return element.TryGetProperty(propertyName, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt32(out value);
    }

    private static bool TryReadOptionalInt32(JsonElement element, string propertyName, out int? value)
    {
        value = null;
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return true;
        }

        if (property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out var parsed))
        {
            return false;
        }

        value = parsed;
        return true;
    }

    private static bool TryReadOptionalBoolean(JsonElement element, string propertyName, out bool? value)
    {
        value = null;
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return true;
        }

        if (property.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return false;
        }

        value = property.GetBoolean();
        return true;
    }

    private static bool TryReadStringArray(JsonElement element, string propertyName, out IReadOnlyList<string> values)
    {
        values = [];
        return element.TryGetProperty(propertyName, out var property) && TryReadStringArray(property, out values);
    }

    private static bool TryReadStringArray(JsonElement element, out IReadOnlyList<string> values)
    {
        values = [];
        if (element.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var readValues = new List<string>();
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || item.GetString() is not { } value)
            {
                return false;
            }

            readValues.Add(value);
        }

        values = readValues;
        return true;
    }

    private static Result<ProviderModelCatalogSnapshot> Unreadable() =>
        OperationError.UnprocessableInput(
            "The provider model catalog is not readable.",
            ProviderSettingsErrorCode.CatalogUnreadable);
}
