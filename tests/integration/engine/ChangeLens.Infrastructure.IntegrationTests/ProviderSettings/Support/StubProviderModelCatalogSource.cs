using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;

/// <summary>
///     Returns one fixed catalog result in place of the embedded snapshot.
/// </summary>
internal sealed class StubProviderModelCatalogSource : IProviderModelCatalogSource
{
    private readonly Result<ProviderModelCatalogSnapshot> _result;

    /// <summary>
    ///     Initializes a new instance of the <see cref="StubProviderModelCatalogSource" /> class.
    /// </summary>
    /// <param name="result">The catalog result to return. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="result" /> is <see langword="null" />.</exception>
    internal StubProviderModelCatalogSource(Result<ProviderModelCatalogSnapshot> result)
    {
        ArgumentNullException.ThrowIfNull(result);

        this._result = result;
    }

    /// <inheritdoc />
    public Result<ProviderModelCatalogSnapshot> Read() => this._result;
}
