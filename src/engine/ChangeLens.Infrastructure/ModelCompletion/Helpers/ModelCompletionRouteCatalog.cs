namespace ChangeLens.Infrastructure.ModelCompletion.Helpers;

/// <summary>
///     Exposes the fixed completion destination for a supported provider.
/// </summary>
/// <remarks>
///     The catalog is the only display source for a configured provider profile. It resolves through the same fixed route
///     table every completion request uses and never accepts a caller-supplied destination.
/// </remarks>
public static class ModelCompletionRouteCatalog
{
    /// <summary>
    ///     Resolves the fixed base address for a provider and optional local port.
    /// </summary>
    /// <param name="provider">The provider identifier. Cannot be <see langword="null" />.</param>
    /// <param name="port">The local provider port; ignored for hosted providers.</param>
    /// <param name="destination">The resolved base address, or an empty string when the provider is unsupported.</param>
    /// <returns>
    ///     <see langword="true" /> when the provider is supported and, for the local provider, the port is valid;
    ///     otherwise, <see langword="false" />.
    /// </returns>
    public static bool TryGetDestination(string provider, int? port, out string destination)
    {
        destination = string.Empty;
        if (!ModelCompletionRouteTable.TryResolve(provider, port, out var route))
        {
            return false;
        }

        destination = route.BaseAddress;
        return true;
    }
}
