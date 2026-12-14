using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Support;

/// <summary>
///     Provides an absent, configured, or failed provider profile state for coordinator unit tests.
/// </summary>
internal sealed class StubProviderProfileStore(
    ProviderProfileState? state = null,
    OperationError? readFailure = null) : IProviderProfileStore
{
    public Task<Result<ProviderProfile?>> ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(this.ReadAsyncValue());

    public Task<Result<ProviderProfileState>> ReadStateAsync(CancellationToken cancellationToken) =>
        Task.FromResult(readFailure is null
            ? Result.Success(state ?? new ProviderProfileState(ProviderProfileStateKind.Absent))
            : Result.Fail<ProviderProfileState>(readFailure));

    public Task<Result> WriteAsync(ProviderProfile profile, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The write operation was not configured.");

    public Task<Result> RemoveAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException("The remove operation was not configured.");

    private Result<ProviderProfile?> ReadAsyncValue()
    {
        if (readFailure is not null)
        {
            return Result.Fail<ProviderProfile?>(readFailure);
        }

        return state is { Kind: ProviderProfileStateKind.Configured, Profile: { } profile }
            ? Result.Success<ProviderProfile?>(profile)
            : Result.Success<ProviderProfile?>(null);
    }
}
