using System.Globalization;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Infrastructure.ModelCompletion.Constants;
using ChangeLens.Infrastructure.ModelCompletion.Models;

namespace ChangeLens.Infrastructure.ModelCompletion.Helpers;

/// <summary>
///     Resolves a supported provider identifier to its one fixed completion destination and wire settings.
/// </summary>
/// <remarks>
///     The table is explicit and static. An unknown provider or an invalid local port is rejected instead of falling back to a
///     configured or derived destination.
/// </remarks>
internal static class ModelCompletionRouteTable
{
    private static readonly IReadOnlyDictionary<string, ModelCompletionRoute> Routes =
        new Dictionary<string, ModelCompletionRoute>(StringComparer.Ordinal)
        {
            [ProviderSettingsConstants.OpenRouterProvider] = new(
                ProviderSettingsConstants.OpenRouterProvider,
                ModelCompletionRouteConstants.OpenRouterBaseAddress,
                ModelCompletionProtocol.ChatCompletions,
                ModelCompletionAuthentication.Bearer,
                ModelCompletionOutputCap.MaximumCompletionTokens),
            [ProviderSettingsConstants.OpenAiProvider] = new(
                ProviderSettingsConstants.OpenAiProvider,
                ModelCompletionRouteConstants.OpenAiBaseAddress,
                ModelCompletionProtocol.ChatCompletions,
                ModelCompletionAuthentication.Bearer,
                ModelCompletionOutputCap.MaximumCompletionTokens),
            [ProviderSettingsConstants.GeminiProvider] = new(
                ProviderSettingsConstants.GeminiProvider,
                ModelCompletionRouteConstants.GeminiBaseAddress,
                ModelCompletionProtocol.ChatCompletions,
                ModelCompletionAuthentication.Bearer,
                ModelCompletionOutputCap.MaximumTokens),
            [ProviderSettingsConstants.DeepSeekProvider] = new(
                ProviderSettingsConstants.DeepSeekProvider,
                ModelCompletionRouteConstants.DeepSeekBaseAddress,
                ModelCompletionProtocol.ChatCompletions,
                ModelCompletionAuthentication.Bearer,
                ModelCompletionOutputCap.MaximumTokens),
            [ProviderSettingsConstants.OpenCodeProvider] = new(
                ProviderSettingsConstants.OpenCodeProvider,
                ModelCompletionRouteConstants.OpenCodeBaseAddress,
                ModelCompletionProtocol.ChatCompletions,
                ModelCompletionAuthentication.Bearer,
                ModelCompletionOutputCap.MaximumTokens),
            [ProviderSettingsConstants.LocalProvider] = new(
                ProviderSettingsConstants.LocalProvider,
                string.Empty,
                ModelCompletionProtocol.ChatCompletions,
                ModelCompletionAuthentication.None,
                ModelCompletionOutputCap.MaximumTokens),
            [ProviderSettingsConstants.AnthropicProvider] = new(
                ProviderSettingsConstants.AnthropicProvider,
                ModelCompletionRouteConstants.AnthropicBaseAddress,
                ModelCompletionProtocol.AnthropicMessages,
                ModelCompletionAuthentication.AnthropicApiKey,
                ModelCompletionOutputCap.MaximumTokens),
        };

    /// <summary>
    ///     Resolves a provider identifier and optional local port to its fixed route.
    /// </summary>
    /// <param name="provider">The provider identifier. Cannot be <see langword="null" />.</param>
    /// <param name="port">The local provider port; ignored for hosted providers.</param>
    /// <param name="route">The resolved route, or <see langword="null" /> when the provider is unknown.</param>
    /// <returns>
    ///     <see langword="true" /> when the provider is supported and, for the local provider, the port is valid; otherwise,
    ///     <see langword="false" />.
    /// </returns>
    internal static bool TryResolve(string provider, int? port, out ModelCompletionRoute route)
    {
        route = null!;
        if (!Routes.TryGetValue(provider.Trim(), out var resolved))
        {
            return false;
        }

        if (!resolved.IsLocal)
        {
            route = resolved;
            return true;
        }

        if (port is not { } localPort
            || localPort < ProviderSettingsConstants.MinimumPort
            || localPort > ProviderSettingsConstants.MaximumPort)
        {
            return false;
        }

        route = resolved with
        {
            BaseAddress = string.Format(
                CultureInfo.InvariantCulture, ModelCompletionRouteConstants.LocalBaseAddressFormat, localPort),
        };
        return true;
    }
}
