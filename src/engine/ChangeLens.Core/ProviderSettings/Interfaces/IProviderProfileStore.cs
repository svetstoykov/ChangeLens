using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.ProviderSettings.Interfaces;

/// <summary>
///     Defines durable access to the single active AI provider profile.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. They serve one request and do not need to be thread-safe.
/// </remarks>
public interface IProviderProfileStore
{
    /// <summary>
    ///     Asynchronously reads the active provider profile.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the profile, or
    ///     <see langword="null" /> when no profile file exists. Fails with <c>providerSettings.unreadable</c> when the file
    ///     exists but is not a valid profile, or <c>providerSettings.storageFailed</c> when the file cannot be read.
    /// </returns>
    Task<Result<ProviderProfile?>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously inspects the active provider profile and its recoverable state.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains an absent state, the configured
    ///     profile, or an unreadable state with the SHA-256 hex digest of the file bytes. Fails with
    ///     <c>providerSettings.storageFailed</c> when the file cannot be read.
    /// </returns>
    Task<Result<ProviderProfileState>> ReadStateAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously replaces the active provider profile.
    /// </summary>
    /// <param name="profile">The complete profile to store. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. Fails with <c>providerSettings.invalidProfile</c> when the
    ///     profile violates a field rule, <c>providerSettings.profileTooLarge</c> when it exceeds the size bound, or
    ///     <c>providerSettings.storageFailed</c> when the file cannot be replaced.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="profile" /> is <see langword="null" />.</exception>
    Task<Result> WriteAsync(ProviderProfile profile, CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously removes the active provider profile.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. Succeeds when the profile is removed or was already absent.
    ///     Fails with <c>providerSettings.storageFailed</c> when the file cannot be removed.
    /// </returns>
    Task<Result> RemoveAsync(CancellationToken cancellationToken);
}
