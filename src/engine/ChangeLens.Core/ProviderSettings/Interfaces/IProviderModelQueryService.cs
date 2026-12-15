using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.ProviderSettings.Interfaces;

/// <summary>
///     Defines queries over the bundled provider model catalog.
/// </summary>
/// <remarks>
///     Implementations are registered as singletons. They read only the embedded snapshot and do not need to be
///     thread-safe.
/// </remarks>
public interface IProviderModelQueryService
{
    /// <summary>
    ///     Lists the filtered catalog models for one provider.
    /// </summary>
    /// <param name="provider">The ChangeLens provider identifier. Cannot be <see langword="null" />.</param>
    /// <returns>
    ///     A successful result containing the models ordered by display name and whether manual entry is allowed, or a
    ///     failure when the provider is unsupported or the snapshot cannot be read.
    /// </returns>
    Result<ProviderModelList> List(string provider);
}
