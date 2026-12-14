using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using ChangeLens.Infrastructure.ProviderSettings.Helpers;

namespace ChangeLens.Infrastructure.ProviderSettings.Services;

/// <summary>
///     Loads the provider model catalog embedded in the Infrastructure assembly.
/// </summary>
/// <remarks>
///     This service is registered as a singleton and reads the resource once during construction. It never reads the network
///     or a file outside the assembly.
/// </remarks>
internal sealed class EmbeddedProviderModelCatalogSource : IProviderModelCatalogSource
{
    private readonly Result<ProviderModelCatalogSnapshot> _snapshot;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmbeddedProviderModelCatalogSource" /> class.
    /// </summary>
    public EmbeddedProviderModelCatalogSource()
    {
        this._snapshot = Load();
    }

    /// <inheritdoc />
    public Result<ProviderModelCatalogSnapshot> Read() => this._snapshot;

    private static Result<ProviderModelCatalogSnapshot> Load()
    {
        var assembly = typeof(EmbeddedProviderModelCatalogSource).Assembly;
        using var stream = assembly.GetManifestResourceStream(ProviderModelCatalogConstants.ResourceName);
        if (stream is null || stream.Length <= 0 || stream.Length > ProviderModelCatalogConstants.MaximumCatalogBytes)
        {
            return Unreadable();
        }

        var buffer = new byte[stream.Length];
        stream.ReadExactly(buffer);
        return ProviderModelCatalogJson.Read(buffer);
    }

    private static Result<ProviderModelCatalogSnapshot> Unreadable() =>
        OperationError.UnprocessableInput(
            "The provider model catalog is not readable.",
            ProviderSettingsErrorCode.CatalogUnreadable);
}
