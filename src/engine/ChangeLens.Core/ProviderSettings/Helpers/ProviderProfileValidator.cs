using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.ProviderSettings.Helpers;

/// <summary>
///     Validates AI provider profiles against the version 1 field rules.
/// </summary>
public static class ProviderProfileValidator
{
    /// <summary>
    ///     Validates one provider profile against the version 1 field rules.
    /// </summary>
    /// <param name="profile">The profile to validate. Cannot be <see langword="null" />.</param>
    /// <returns>
    ///     A successful result when the profile satisfies every rule; otherwise, a validation failure that names the
    ///     offending field without its value.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="profile" /> is <see langword="null" />.</exception>
    public static Result Validate(ProviderProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.Version != ProviderSettingsConstants.CurrentVersion)
        {
            return Invalid("version", "must be 1.");
        }

        if (string.IsNullOrEmpty(profile.Revision))
        {
            return Invalid("revision", "must not be empty.");
        }

        if (profile.Revision.Length > ProviderSettingsConstants.MaximumRevisionLength)
        {
            return Invalid("revision", "must be at most 64 characters.");
        }

        if (!IsSupportedProvider(profile.Provider))
        {
            return Invalid("provider", "must be a supported provider identifier.");
        }

        if (!IsSupportedConnection(profile.Provider, profile.Connection))
        {
            return Invalid("connection", "must match the provider.");
        }

        if (!IsValidModel(profile.Model))
        {
            return Invalid("model", "must be trimmed, nonempty, single line, and at most 256 characters.");
        }

        if (profile.ContextWindowTokens <= 0)
        {
            return Invalid("contextWindowTokens", "must be positive.");
        }

        if (profile.MaxOutputTokens <= 0 || profile.MaxOutputTokens > profile.ContextWindowTokens)
        {
            return Invalid("maxOutputTokens", "must be positive and at most contextWindowTokens.");
        }

        if (profile.InputLimitTokens is { } inputLimitTokens
            && (inputLimitTokens <= 0 || inputLimitTokens > profile.ContextWindowTokens))
        {
            return Invalid("inputLimitTokens", "must be positive and at most contextWindowTokens when present.");
        }

        if (profile.Provider == ProviderSettingsConstants.LocalProvider)
        {
            if (profile.Port is not { } port
                || port < ProviderSettingsConstants.MinimumPort
                || port > ProviderSettingsConstants.MaximumPort)
            {
                return Invalid("port", "must be between 1 and 65535 for the local provider.");
            }

            if (profile.ApiKey is not null)
            {
                return Invalid("apiKey", "must be absent for the local provider.");
            }

            return Result.Success();
        }

        if (profile.Port is not null)
        {
            return Invalid("port", "must be absent for hosted providers.");
        }

        if (!IsValidApiKey(profile.ApiKey))
        {
            return Invalid(
                "apiKey",
                "must be trimmed, nonempty, single line, free of whitespace and control characters, and at most 1024 characters.");
        }

        return Result.Success();
    }

    private static bool IsSupportedProvider(string provider) =>
        IsHostedProvider(provider) || provider == ProviderSettingsConstants.LocalProvider;

    private static bool IsHostedProvider(string provider) =>
        provider is ProviderSettingsConstants.OpenAiProvider
            or ProviderSettingsConstants.AnthropicProvider
            or ProviderSettingsConstants.GeminiProvider
            or ProviderSettingsConstants.DeepSeekProvider
            or ProviderSettingsConstants.OpenRouterProvider
            or ProviderSettingsConstants.OpenCodeProvider;

    private static bool IsSupportedConnection(string provider, string connection) =>
        provider == ProviderSettingsConstants.LocalProvider
            ? connection == ProviderSettingsConstants.LocalConnection
            : IsHostedProvider(provider) && connection == ProviderSettingsConstants.ApiKeyConnection;

    private static bool IsValidModel(string model) =>
        !string.IsNullOrEmpty(model)
        && model.Length <= ProviderSettingsConstants.MaximumModelLength
        && string.Equals(model, model.Trim(), StringComparison.Ordinal)
        && model.AsSpan().IndexOfAny('\r', '\n') < 0;

    private static bool IsValidApiKey(string? apiKey)
    {
        if (string.IsNullOrEmpty(apiKey) || apiKey.Length > ProviderSettingsConstants.MaximumApiKeyLength)
        {
            return false;
        }

        foreach (var character in apiKey)
        {
            if (char.IsWhiteSpace(character) || char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }

    private static Result Invalid(string field, string requirement) =>
        Result.Fail(
            OperationError.Validation(
                $"The provider profile field '{field}' {requirement}",
                ProviderSettingsErrorCode.InvalidProfile));
}
