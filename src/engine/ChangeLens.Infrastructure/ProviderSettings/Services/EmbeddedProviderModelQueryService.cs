using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Infrastructure.ProviderSettings.Services;

/// <summary>
///     Lists filtered provider catalog models from the embedded snapshot.
/// </summary>
/// <remarks>
///     This service is registered as a singleton. It reads the embedded catalog and re-applies the shared filter so a
///     snapshot model never bypasses the current limit rules.
/// </remarks>
internal sealed class EmbeddedProviderModelQueryService : IProviderModelQueryService
{
    private readonly IProviderModelCatalogSource _catalogSource;
    private readonly EvidenceBinderOptions _binderOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmbeddedProviderModelQueryService" /> class.
    /// </summary>
    /// <param name="catalogSource">The embedded catalog source. Cannot be <see langword="null" />.</param>
    /// <param name="binderOptions">The configured evidence binder budget. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="catalogSource" /> is <see langword="null" />.
    ///     -or-
    ///     <paramref name="binderOptions" /> is <see langword="null" />.
    /// </exception>
    public EmbeddedProviderModelQueryService(IProviderModelCatalogSource catalogSource, EvidenceBinderOptions binderOptions)
    {
        ArgumentNullException.ThrowIfNull(catalogSource);
        ArgumentNullException.ThrowIfNull(binderOptions);

        this._catalogSource = catalogSource;
        this._binderOptions = binderOptions;
    }

    /// <inheritdoc />
    public Result<ProviderModelList> List(string provider)
    {
        if (string.IsNullOrEmpty(provider) || !ProviderSettingsConstants.SupportedProviders.Contains(provider))
        {
            return Result.Fail<ProviderModelList>(
                OperationError.Validation(
                    "The provider settings field 'provider' must be a supported provider identifier.",
                    ProviderSettingsErrorCode.InvalidProvider));
        }

        if (string.Equals(provider, ProviderSettingsConstants.LocalProvider, StringComparison.Ordinal))
        {
            return Result.Success(new ProviderModelList([], AllowsManualEntry: true));
        }

        var snapshotResult = this._catalogSource.Read();
        if (snapshotResult.IsFailure)
        {
            return Result.ErrorFromResult<ProviderModelList>(snapshotResult);
        }

        var providerModels = snapshotResult.Data!.Models.Where(
            model => string.Equals(model.Provider, provider, StringComparison.Ordinal));
        var filterResult = ProviderModelCatalogFilter.Filter(providerModels, this._binderOptions);
        var models = filterResult.CompatibleModels
            .OrderBy(model => model.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(model => model.DisplayName, StringComparer.Ordinal)
            .ThenBy(model => model.Identifier, StringComparer.Ordinal)
            .Select(model => new ProviderModelOption(
                model.Identifier,
                model.DisplayName,
                model.ContextWindowTokens,
                model.MaxOutputTokens,
                model.InputLimitTokens))
            .ToArray();
        return Result.Success(
            new ProviderModelList(models, ProviderSettingsConstants.ManualEntryProviders.Contains(provider)));
    }
}
