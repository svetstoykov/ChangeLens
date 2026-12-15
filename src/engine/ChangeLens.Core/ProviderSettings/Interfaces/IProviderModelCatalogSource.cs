using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.ProviderSettings.Interfaces;

/// <summary>
///     Defines access to the bundled provider model catalog.
/// </summary>
/// <remarks>
///     Implementations are registered as singletons. They read only the snapshot embedded in the assembly and never use the
///     network or an external file.
/// </remarks>
public interface IProviderModelCatalogSource
{
    /// <summary>
    ///     Reads the bundled provider model catalog.
    /// </summary>
    /// <returns>
    ///     A successful result containing the catalog when the snapshot is readable; otherwise, an unprocessable-input
    ///     failure that carries no catalog content.
    /// </returns>
    Result<ProviderModelCatalogSnapshot> Read();
}
