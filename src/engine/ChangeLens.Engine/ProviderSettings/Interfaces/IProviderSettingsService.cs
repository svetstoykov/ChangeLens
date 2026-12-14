using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.ProviderSettings.Models;

namespace ChangeLens.Engine.ProviderSettings.Interfaces;

/// <summary>
///     Defines the provider settings use cases exposed to protocol action handlers.
/// </summary>
internal interface IProviderSettingsService
{
    /// <summary>Asynchronously reads the saved provider settings state.</summary>
    /// <param name="cancellationToken">The token that cancels the operation.</param>
    /// <returns>A task whose result contains the saved state, profile summary, or recovery revision.</returns>
    Task<Result<ProviderSettingsGetResult>> GetAsync(CancellationToken cancellationToken);

    /// <summary>Lists the bundled models for one provider without a network request.</summary>
    /// <param name="provider">The provider identifier, or <see langword="null" /> when unavailable.</param>
    /// <returns>A result containing the models and whether manual entry is allowed.</returns>
    Result<ProviderSettingsModelsResult> ListModels(string? provider);

    /// <summary>Asynchronously probes and saves one provider profile.</summary>
    /// <param name="parameters">The complete profile and revision request. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">The token that cancels the operation.</param>
    /// <returns>A task whose result contains the saved profile summary or the safe failure.</returns>
    Task<Result<ProviderSettingsSavedResult>> TestAndSaveAsync(
        ProviderSettingsTestAndSaveParameters parameters,
        CancellationToken cancellationToken);

    /// <summary>Asynchronously removes the saved provider profile after revision validation.</summary>
    /// <param name="expectedRevision">The revision the caller last observed, or <see langword="null" /> for absent.</param>
    /// <param name="cancellationToken">The token that cancels the operation.</param>
    /// <returns>A task whose result indicates the profile was removed.</returns>
    Task<Result<ProviderSettingsRemovedResult>> RemoveAsync(string? expectedRevision, CancellationToken cancellationToken);
}
