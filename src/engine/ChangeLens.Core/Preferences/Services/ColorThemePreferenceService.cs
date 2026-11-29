using ChangeLens.Core.Preferences.Interfaces;
using ChangeLens.Core.Preferences.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Preferences.Services;

/// <summary>
///     Provides the approved color-theme preference use cases.
/// </summary>
/// <remarks>
///     The Engine registers this service as scoped. It serves one request and does not need to be thread-safe.
/// </remarks>
/// <param name="store">The durable color-theme preference store. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException"><paramref name="store" /> is <see langword="null" />.</exception>
public sealed class ColorThemePreferenceService(IColorThemePreferenceStore store) : IColorThemePreferenceService
{
    private readonly IColorThemePreferenceStore _store = store ?? throw new ArgumentNullException(nameof(store));

    /// <inheritdoc />
    public Task<Result<ColorTheme?>> GetAsync(CancellationToken cancellationToken) =>
        this._store.GetAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Result> SetAsync(ColorTheme colorTheme, CancellationToken cancellationToken) =>
        this._store.SetAsync(colorTheme, cancellationToken);
}
