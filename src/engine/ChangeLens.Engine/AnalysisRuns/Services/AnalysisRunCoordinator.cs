using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Comparisons.Interfaces;
using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.Repositories.Interfaces;
using ChangeLens.Core.Repositories.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Interfaces;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Engine.AnalysisRuns.Services;

/// <summary>
///     Orchestrates the analysis-run use cases over the durable store and comparison-freshness capability.
/// </summary>
/// <remarks>
///     The Engine registers this service as scoped. It serves one protocol request and does not need to be thread-safe.
/// </remarks>
/// <param name="store">The durable analysis-run store.</param>
/// <param name="freshnessChecker">The comparison-freshness capability that gates run acceptance.</param>
/// <param name="pathResolver">The physical repository path resolver.</param>
/// <param name="pathKeyProvider">The platform-specific canonical-path key provider.</param>
/// <param name="processorControl">The background analysis processor control.</param>
/// <param name="timeProvider">The time source for run timestamps.</param>
/// <param name="logger">The logger for run lifecycle outcomes.</param>
internal sealed class AnalysisRunCoordinator(
    IAnalysisRunStore store,
    IGitComparisonFreshnessChecker freshnessChecker,
    IRepositoryPathResolver pathResolver,
    ICanonicalRepositoryPathKeyProvider pathKeyProvider,
    IAnalysisProcessorControl processorControl,
    TimeProvider timeProvider,
    ILogger<AnalysisRunCoordinator> logger) : IAnalysisRunCoordinator
{
    /// <inheritdoc />
    public async Task<Result<AnalysisStartOutcome>> StartAsync(string? path, string? target, string? source, string? freshnessToken,
        string? changeContext, CancellationToken cancellationToken)
    {
        var freshnessResult = await freshnessChecker.CheckAsync(path, target, source, freshnessToken, cancellationToken);
        if (freshnessResult.IsFailure)
        {
            return Result.ErrorFromResult<AnalysisStartOutcome>(freshnessResult);
        }

        var freshnessCheck = freshnessResult.Data!;
        if (freshnessCheck.State == ComparisonFreshnessState.Stale)
        {
            logger.LogInformation("Rejected analysis run acceptance for target {Target} because the comparison freshness state is stale.", target);
            return new AnalysisStartOutcome(AnalysisStartOutcomeKind.RejectedStale, null, null, null);
        }

        var repository = freshnessCheck.Repository!;
        var headRevision = source is null
            ? repository.Head switch
            {
                BranchRepositoryHead branch => branch.Revision,
                DetachedRepositoryHead detached => detached.Revision,
                _ => throw new ArgumentOutOfRangeException(nameof(repository), "Unapproved repository head shape."),
            }
            : freshnessCheck.SourceRevision!;
        var canonicalPathKey = pathKeyProvider.CreateKey(repository.CanonicalPath);
        var requestedAt = timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
        var acceptance = new AnalysisRunAcceptance(
            canonicalPathKey,
            repository.Name,
            repository.CanonicalPath,
            headRevision,
            target!,
            freshnessCheck.TargetRevision!,
            freshnessToken!,
            changeContext,
            requestedAt,
            source);

        var outcome = await store.CreateOrReturnActiveAsync(acceptance, cancellationToken);
        if (outcome is { IsSuccess: true, Data.Kind: AnalysisStartOutcomeKind.Accepted })
        {
            processorControl.SignalPendingWork();
        }

        return outcome;
    }

    /// <inheritdoc />
    public async Task<Result<AnalysisRunDetail?>> GetActiveAsync(string? path, CancellationToken cancellationToken)
    {
        var keyResult = await this.ResolveCanonicalPathKeyAsync(path, cancellationToken);
        if (keyResult.IsFailure)
        {
            return Result.ErrorFromResult<AnalysisRunDetail?>(keyResult);
        }

        return await store.GetActiveByRepositoryAsync(keyResult.Data!, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AnalysisRunReference?>> GetLastCompletedAsync(string? path, CancellationToken cancellationToken)
    {
        var keyResult = await this.ResolveCanonicalPathKeyAsync(path, cancellationToken);
        if (keyResult.IsFailure)
        {
            return Result.ErrorFromResult<AnalysisRunReference?>(keyResult);
        }

        return await store.GetLastCompletedByRepositoryAsync(keyResult.Data!, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AnalysisRunHistoryEntry>>> GetHistoryAsync(
        string? path,
        CancellationToken cancellationToken)
    {
        var canonicalPathResult = await this.ResolveCanonicalPathAsync(path, cancellationToken);
        if (canonicalPathResult.IsFailure)
        {
            return Result.ErrorFromResult<IReadOnlyList<AnalysisRunHistoryEntry>>(canonicalPathResult);
        }

        var canonicalPath = canonicalPathResult.Data!;
        var canonicalPathKey = pathKeyProvider.CreateKey(canonicalPath);
        var recordsResult = await store.GetHistoryByRepositoryAsync(canonicalPathKey, cancellationToken);
        if (recordsResult.IsFailure)
        {
            return Result.ErrorFromResult<IReadOnlyList<AnalysisRunHistoryEntry>>(recordsResult);
        }

        var currentTokens = new Dictionary<(string Target, string? Source), string?>();
        var entries = new List<AnalysisRunHistoryEntry>(recordsResult.Data!.Count);
        foreach (var record in recordsResult.Data!)
        {
            var comparisonKey = (record.Target, record.Source);
            if (!currentTokens.TryGetValue(comparisonKey, out var currentToken))
            {
                var tokenResult = await freshnessChecker.GetCurrentTokenAsync(
                    canonicalPath, record.Target, record.Source, cancellationToken);
                currentToken = tokenResult.IsSuccess ? tokenResult.Data : null;
                currentTokens.Add(comparisonKey, currentToken);
            }

            var freshness = currentToken is null
                ? AnalysisRunFreshness.Unknown
                : StringComparer.Ordinal.Equals(currentToken, record.FreshnessToken)
                    ? AnalysisRunFreshness.Current
                    : AnalysisRunFreshness.Stale;
            entries.Add(new AnalysisRunHistoryEntry(
                record.RunId,
                record.RequestedAtUnixMilliseconds,
                record.TerminalAtUnixMilliseconds,
                record.State,
                record.Target,
                record.Source,
                record.FailureCode,
                record.FindingCounts,
                record.ExcludedUncommittedTotal,
                freshness));
        }

        logger.LogInformation(
            "Read {RunCount} analysis run history entr(ies) across {ComparisonCount} comparison pair(s).",
            entries.Count, currentTokens.Count);
        return entries;
    }

    /// <inheritdoc />
    public Task<Result> DeleteRunAsync(Guid runId, CancellationToken cancellationToken) =>
        store.DeleteRunAsync(runId, cancellationToken);

    /// <inheritdoc />
    public Task<Result<AnalysisRunDetail>> PollRunAsync(Guid runId, CancellationToken cancellationToken) =>
        store.GetDetailAsync(runId, cancellationToken);

    /// <inheritdoc />
    public Task<Result<AnalysisReadingProjection?>> GetReadingProjectionAsync(Guid runId, CancellationToken cancellationToken) =>
        store.GetReadingProjectionAsync(runId, cancellationToken);

    /// <inheritdoc />
    public async Task<Result> CancelAsync(Guid runId, CancellationToken cancellationToken)
    {
        var atUnixMilliseconds = timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
        var detailResult = await store.RequestCancellationAsync(runId, atUnixMilliseconds, cancellationToken);
        if (detailResult.IsFailure)
        {
            return Result.ErrorFromResult(detailResult);
        }

        processorControl.RequestRunCancellation(runId);
        processorControl.SignalPendingWork();
        return Result.Success();
    }

    private async Task<Result<string>> ResolveCanonicalPathAsync(string? path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return OperationError.NotFound("The repository path could not be resolved to an available repository.",
                AnalysisErrorCode.RepositoryUnavailable);
        }

        var resolution = await pathResolver.ResolveAsync(path, cancellationToken);
        if (resolution.IsFailure)
        {
            return OperationError.NotFound("The repository path could not be resolved to an available repository.",
                AnalysisErrorCode.RepositoryUnavailable);
        }

        return Result.Success<string>(resolution.Data!);
    }

    private async Task<Result<string>> ResolveCanonicalPathKeyAsync(string? path, CancellationToken cancellationToken)
    {
        var canonicalPathResult = await this.ResolveCanonicalPathAsync(path, cancellationToken);
        if (canonicalPathResult.IsFailure)
        {
            return Result.ErrorFromResult<string>(canonicalPathResult);
        }

        return Result.Success<string>(pathKeyProvider.CreateKey(canonicalPathResult.Data!));
    }
}
