using ChangeLens.Core.Repositories.Interfaces;
using ChangeLens.Core.Repositories.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Repositories.Services;

/// <summary>
///     Coordinates repository inspection with durable repository history.
/// </summary>
/// <remarks>
///     The Engine registers this service as scoped. It serves one request and does not need to be thread-safe.
/// </remarks>
/// <param name="repositoryInspector">The read-only repository inspector. Cannot be <see langword="null" />.</param>
/// <param name="historyStore">The durable repository-history store. Cannot be <see langword="null" />.</param>
/// <param name="pathKeyProvider">The platform-specific canonical-path key provider. Cannot be <see langword="null" />.</param>
/// <param name="timeProvider">The time source used for explicit-open timestamps. Cannot be <see langword="null" />.</param>
/// <param name="logger">The logger for repository history outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">A constructor argument is <see langword="null" />.</exception>
public sealed class RepositoryHistoryService(
    IRepositoryInspector repositoryInspector,
    IRepositoryHistoryStore historyStore,
    ICanonicalRepositoryPathKeyProvider pathKeyProvider,
    TimeProvider timeProvider,
    ILogger<RepositoryHistoryService> logger) : IRepositoryHistoryService
{
    private readonly IRepositoryInspector _repositoryInspector =
        repositoryInspector ?? throw new ArgumentNullException(nameof(repositoryInspector));
    private readonly IRepositoryHistoryStore _historyStore = historyStore ?? throw new ArgumentNullException(nameof(historyStore));
    private readonly ICanonicalRepositoryPathKeyProvider _pathKeyProvider =
        pathKeyProvider ?? throw new ArgumentNullException(nameof(pathKeyProvider));
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    private readonly ILogger<RepositoryHistoryService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<OpenedRepository>> OpenAsync(string path, CancellationToken cancellationToken)
    {
        var inspectionResult = await this._repositoryInspector.InspectAsync(path, cancellationToken);
        if (inspectionResult.IsFailure)
        {
            this._logger.LogWarning("Failed to open the selected repository: inspection did not produce a repository.");
            return Result.ErrorFromResult<OpenedRepository>(inspectionResult);
        }

        var repository = inspectionResult.Data!;
        var recordResult = await this._historyStore.RecordOpenAsync(
            repository.CanonicalPath, this._pathKeyProvider.CreateKey(repository.CanonicalPath), repository.Name,
            this._timeProvider.GetUtcNow().ToUnixTimeMilliseconds(), cancellationToken);
        if (recordResult.IsFailure)
        {
            return Result.ErrorFromResult<OpenedRepository>(recordResult);
        }

        this._logger.LogInformation("Opened repository {RepositoryName}.", repository.Name);
        return Result.Success(new OpenedRepository(recordResult.Data!, repository));
    }

    /// <inheritdoc />
    public async Task<Result<RepositoryRestoration>> RestoreLastAsync(CancellationToken cancellationToken)
    {
        var lastResult = await this._historyStore.GetLastAsync(cancellationToken);
        if (lastResult.IsFailure)
        {
            return Result.ErrorFromResult<RepositoryRestoration>(lastResult);
        }

        var entry = lastResult.Data;
        if (entry is null)
        {
            this._logger.LogDebug("No repository history entry available to restore.");
            return Result.Success(new RepositoryRestoration(null, null));
        }

        var inspectionResult = await this._repositoryInspector.InspectAsync(entry.CanonicalPath, cancellationToken);
        if (inspectionResult.IsFailure)
        {
            this._logger.LogWarning("Failed to restore the last repository: it is no longer inspectable.");
            return Result.ErrorFromResult<RepositoryRestoration>(inspectionResult);
        }

        this._logger.LogInformation("Restored last repository {RepositoryName}.", entry.DisplayName);
        return Result.Success(new RepositoryRestoration(entry, inspectionResult.Data!));
    }

    /// <inheritdoc />
    public Task<Result<RepositoryHistorySnapshot>> ListRecentAsync(CancellationToken cancellationToken) =>
        this._historyStore.ListRecentAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Result> RemoveRecentAsync(Guid repositoryId, CancellationToken cancellationToken) =>
        this._historyStore.RemoveAsync(repositoryId, cancellationToken);

    /// <inheritdoc />
    public Task<Result> SavePreferredTargetAsync(string canonicalPath, string preferredTargetFullName, CancellationToken cancellationToken) =>
        this._historyStore.SetPreferredTargetAsync(this._pathKeyProvider.CreateKey(canonicalPath), preferredTargetFullName, cancellationToken);
}
