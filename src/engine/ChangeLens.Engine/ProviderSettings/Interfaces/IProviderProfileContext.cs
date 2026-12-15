using ChangeLens.Core.ProviderSettings.Models;

namespace ChangeLens.Engine.ProviderSettings.Interfaces;

/// <summary>
///     Holds the provider profile resolved for one request or analysis-run scope.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. The owner sets the profile before resolving provider-backed
///     services and clears it on every exit path.
/// </remarks>
internal interface IProviderProfileContext
{
    /// <summary>Gets the profile set for the current scope, or <see langword="null" /> when none was set.</summary>
    ProviderProfile? Profile { get; }

    /// <summary>Sets the profile for the current scope.</summary>
    /// <param name="profile">The resolved profile. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="profile" /> is <see langword="null" />.</exception>
    void Set(ProviderProfile profile);

    /// <summary>Releases the profile held by the current scope.</summary>
    void Clear();
}
