using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.ProviderSettings.Models;
using ChangeLens.Infrastructure.ModelCompletion.Helpers;

namespace ChangeLens.Engine.ProviderSettings.Helpers;

/// <summary>
///     Maps one provider profile to its key-free protocol summary.
/// </summary>
internal static class ProviderSettingsSummaryMapper
{
    /// <summary>
    ///     Maps a validated profile to its summary.
    /// </summary>
    /// <param name="profile">The profile to map. Cannot be <see langword="null" />.</param>
    /// <returns>
    ///     A successful result containing the summary, or an invalid-profile failure when the fixed route cannot be resolved.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="profile" /> is <see langword="null" />.</exception>
    internal static Result<ProviderProfileSummary> Map(ProviderProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (!ModelCompletionRouteCatalog.TryGetDestination(profile.Provider, profile.Port, out var destination))
        {
            return OperationError.Validation(
                "The provider settings field 'provider' does not resolve to a supported destination.",
                ProviderSettingsErrorCode.InvalidProfile);
        }

        return Result.Success(
            new ProviderProfileSummary(
                profile.Revision,
                profile.Provider,
                profile.Connection,
                profile.Model,
                profile.ContextWindowTokens,
                profile.MaxOutputTokens,
                profile.InputLimitTokens,
                profile.Port,
                profile.ApiKey is not null,
                destination));
    }
}
