using System.Text.Json.Serialization;

namespace ChangeLens.Engine.ProviderSettings.Models;

/// <summary>
///     Represents the saved provider settings state and its optional profile or recovery revision.
/// </summary>
/// <param name="State">The stable state discriminator.</param>
/// <param name="Profile">The configured profile summary, or <see langword="null" /> for other states.</param>
/// <param name="RecoveryRevision">The unreadable file recovery revision, or <see langword="null" /> for other states.</param>
internal sealed record ProviderSettingsGetResult(
    string State,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ProviderProfileSummary? Profile,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RecoveryRevision);
