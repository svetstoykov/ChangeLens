using System.Buffers;
using System.Text.Json;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.ProviderSettings.Helpers;

/// <summary>
///     Reads and writes the strict version 1 provider profile JSON document.
/// </summary>
/// <remarks>
///     Reading accepts only a single object with known, unique properties and rejects any document that violates the
///     profile field rules. Writing emits the version 1 property set in a fixed order.
/// </remarks>
public static class ProviderProfileJson
{
    private static readonly IReadOnlySet<string> RequiredProperties = new HashSet<string>(StringComparer.Ordinal)
    {
        ProviderSettingsConstants.VersionProperty,
        ProviderSettingsConstants.RevisionProperty,
        ProviderSettingsConstants.ProviderProperty,
        ProviderSettingsConstants.ConnectionProperty,
        ProviderSettingsConstants.ModelProperty,
        ProviderSettingsConstants.ContextWindowTokensProperty,
        ProviderSettingsConstants.MaxOutputTokensProperty,
    };

    private static readonly IReadOnlySet<string> OptionalProperties = new HashSet<string>(StringComparer.Ordinal)
    {
        ProviderSettingsConstants.InputLimitTokensProperty,
        ProviderSettingsConstants.PortProperty,
        ProviderSettingsConstants.ApiKeyProperty,
    };

    private static readonly IReadOnlySet<string> KnownProperties = new HashSet<string>(
        RequiredProperties.Concat(OptionalProperties),
        StringComparer.Ordinal);

    /// <summary>
    ///     Reads one strict version 1 provider profile from its serialized JSON bytes.
    /// </summary>
    /// <param name="content">The serialized profile bytes.</param>
    /// <returns>
    ///     A successful result containing the profile when the complete document is valid; otherwise, an unreadable
    ///     failure that carries no file content.
    /// </returns>
    public static Result<ProviderProfile> Read(ReadOnlyMemory<byte> content)
    {
        if (content.Length == 0 || content.Length > ProviderSettingsConstants.MaximumProfileBytes)
        {
            return Unreadable();
        }

        try
        {
            using var document = JsonDocument.Parse(content, new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 4,
            });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !HasOnlyKnownUniqueProperties(root)
                || !TryReadRequiredInt32(root, ProviderSettingsConstants.VersionProperty, out var version)
                || !TryReadRequiredString(root, ProviderSettingsConstants.RevisionProperty, out var revision)
                || !TryReadRequiredString(root, ProviderSettingsConstants.ProviderProperty, out var provider)
                || !TryReadRequiredString(root, ProviderSettingsConstants.ConnectionProperty, out var connection)
                || !TryReadRequiredString(root, ProviderSettingsConstants.ModelProperty, out var model)
                || !TryReadRequiredInt32(root, ProviderSettingsConstants.ContextWindowTokensProperty, out var contextWindowTokens)
                || !TryReadRequiredInt32(root, ProviderSettingsConstants.MaxOutputTokensProperty, out var maxOutputTokens)
                || !TryReadOptionalInt32(root, ProviderSettingsConstants.InputLimitTokensProperty, out var inputLimitTokens)
                || !TryReadOptionalInt32(root, ProviderSettingsConstants.PortProperty, out var port)
                || !TryReadOptionalString(root, ProviderSettingsConstants.ApiKeyProperty, out var apiKey))
            {
                return Unreadable();
            }

            var profile = new ProviderProfile(
                version, revision, provider, connection, model, contextWindowTokens, maxOutputTokens, inputLimitTokens, port,
                apiKey);
            return ProviderProfileValidator.Validate(profile).IsSuccess ? Result.Success(profile) : Unreadable();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return Unreadable();
        }
    }

    /// <summary>
    ///     Serializes one provider profile as strict version 1 JSON without a byte-order mark.
    /// </summary>
    /// <param name="profile">The profile to serialize. Cannot be <see langword="null" />.</param>
    /// <returns>The serialized UTF-8 profile bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="profile" /> is <see langword="null" />.</exception>
    public static byte[] Serialize(ProviderProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = false }))
        {
            writer.WriteStartObject();
            writer.WriteNumber(ProviderSettingsConstants.VersionProperty, profile.Version);
            writer.WriteString(ProviderSettingsConstants.RevisionProperty, profile.Revision);
            writer.WriteString(ProviderSettingsConstants.ProviderProperty, profile.Provider);
            writer.WriteString(ProviderSettingsConstants.ConnectionProperty, profile.Connection);
            writer.WriteString(ProviderSettingsConstants.ModelProperty, profile.Model);
            writer.WriteNumber(ProviderSettingsConstants.ContextWindowTokensProperty, profile.ContextWindowTokens);
            writer.WriteNumber(ProviderSettingsConstants.MaxOutputTokensProperty, profile.MaxOutputTokens);
            if (profile.InputLimitTokens is { } inputLimitTokens)
            {
                writer.WriteNumber(ProviderSettingsConstants.InputLimitTokensProperty, inputLimitTokens);
            }

            if (profile.Port is { } port)
            {
                writer.WriteNumber(ProviderSettingsConstants.PortProperty, port);
            }

            if (profile.ApiKey is { } apiKey)
            {
                writer.WriteString(ProviderSettingsConstants.ApiKeyProperty, apiKey);
            }

            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }

    private static bool HasOnlyKnownUniqueProperties(JsonElement root)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in root.EnumerateObject())
        {
            if (!KnownProperties.Contains(property.Name) || !seen.Add(property.Name))
            {
                return false;
            }
        }

        return seen.IsSupersetOf(RequiredProperties);
    }

    private static bool TryReadRequiredString(JsonElement root, string propertyName, out string value)
    {
        value = string.Empty;
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var parsed = element.GetString();
        if (parsed is null)
        {
            return false;
        }

        value = parsed;
        return true;
    }

    private static bool TryReadRequiredInt32(JsonElement root, string propertyName, out int value)
    {
        value = 0;
        return root.TryGetProperty(propertyName, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out value);
    }

    private static bool TryReadOptionalString(JsonElement root, string propertyName, out string? value)
    {
        value = null;
        if (!root.TryGetProperty(propertyName, out var element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString();
        return value is not null;
    }

    private static bool TryReadOptionalInt32(JsonElement root, string propertyName, out int? value)
    {
        value = null;
        if (!root.TryGetProperty(propertyName, out var element))
        {
            return true;
        }

        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out var parsed))
        {
            return false;
        }

        value = parsed;
        return true;
    }

    private static Result<ProviderProfile> Unreadable() =>
        OperationError.UnprocessableInput(
            "The provider profile is not readable.",
            ProviderSettingsErrorCode.Unreadable);
}
