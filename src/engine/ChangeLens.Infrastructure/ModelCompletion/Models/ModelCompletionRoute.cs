using ChangeLens.Core.ProviderSettings.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Represents one fixed completion destination with the authentication, protocol, and output-cap field it requires.
/// </summary>
/// <param name="Provider">The provider identifier that owns the route.</param>
/// <param name="BaseAddress">The fixed base address, including a local port when the provider is local.</param>
/// <param name="Protocol">The request protocol the route uses.</param>
/// <param name="Authentication">The authentication method the route requires.</param>
/// <param name="OutputCap">The request field that carries the output-token cap.</param>
internal sealed record ModelCompletionRoute(
    string Provider,
    string BaseAddress,
    ModelCompletionProtocol Protocol,
    ModelCompletionAuthentication Authentication,
    ModelCompletionOutputCap OutputCap)
{
    /// <summary>
    ///     Gets a value indicating whether the route is the OpenRouter gateway.
    /// </summary>
    internal bool IsOpenRouter => string.Equals(this.Provider, ProviderSettingsConstants.OpenRouterProvider, StringComparison.Ordinal);

    /// <summary>
    ///     Gets a value indicating whether the route is the loopback local provider.
    /// </summary>
    internal bool IsLocal => string.Equals(this.Provider, ProviderSettingsConstants.LocalProvider, StringComparison.Ordinal);
}
