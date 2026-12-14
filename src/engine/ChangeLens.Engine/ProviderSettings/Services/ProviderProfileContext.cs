using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Engine.ProviderSettings.Interfaces;

namespace ChangeLens.Engine.ProviderSettings.Services;

/// <summary>
///     Holds the provider profile resolved for one request or analysis-run scope.
/// </summary>
/// <remarks>
///     The Engine registers this service as scoped. It serves one request or run and does not need to be thread-safe.
/// </remarks>
internal sealed class ProviderProfileContext : IProviderProfileContext
{
    /// <inheritdoc />
    public ProviderProfile? Profile { get; private set; }

    /// <inheritdoc />
    public void Set(ProviderProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        this.Profile = profile;
    }

    /// <inheritdoc />
    public void Clear() => this.Profile = null;
}
