namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents the observable stored provider profile, including the recovery identity of an unreadable file.
/// </summary>
/// <param name="Kind">The stored profile state.</param>
/// <param name="Profile">
///     The stored profile, or <see langword="null" /> unless <paramref name="Kind" /> is
///     <see cref="ProviderProfileStateKind.Configured" />.
/// </param>
/// <param name="RecoveryRevision">
///     The SHA-256 hex digest of the unreadable file bytes, or <see langword="null" /> unless
///     <paramref name="Kind" /> is <see cref="ProviderProfileStateKind.Unreadable" />.
/// </param>
public sealed record ProviderProfileState(
    ProviderProfileStateKind Kind,
    ProviderProfile? Profile = null,
    string? RecoveryRevision = null);
