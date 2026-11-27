using System.Diagnostics;
using ChangeLens.Core.Comparisons.Constants;
using ChangeLens.Core.Comparisons.Helpers;
using ChangeLens.Core.Comparisons.Interfaces;
using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.Git.Constants;
using ChangeLens.Core.Git.Helpers;
using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Core.Git.Models;
using ChangeLens.Core.Repositories.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Comparisons.Services;

/// <summary>
///     Checks whether a prepared comparison still matches local repository facts.
/// </summary>
/// <remarks>
///     <para>
///         The Engine registers this service as scoped. It serves one request and does not need to be thread-safe.
///     </para>
///     <para>
///         The check reads only the compact facts that contribute to a prepared freshness token and does not
///         replace the prepared comparison summary.
///     </para>
/// </remarks>
/// <param name="repositoryInspector">The repository inspection service. Cannot be <see langword="null" />.</param>
/// <param name="targetDiscovery">The comparison-target discovery service. Cannot be <see langword="null" />.</param>
/// <param name="commandRunner">The controlled Git process boundary. Cannot be <see langword="null" />.</param>
/// <param name="logger">The logger for freshness-check outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="repositoryInspector" />, <paramref name="targetDiscovery" />,
///     <paramref name="commandRunner" />, or <paramref name="logger" /> is <see langword="null" />.
/// </exception>
public sealed class GitComparisonFreshnessChecker(
    IGitRepositoryInspector repositoryInspector,
    IGitComparisonTargetDiscovery targetDiscovery,
    IGitCommandRunner commandRunner,
    ILogger<GitComparisonFreshnessChecker> logger)
    : IGitComparisonFreshnessChecker
{
    private static readonly OperationError InvalidFreshnessTokenError = OperationError.Validation(
        "The comparison freshness token is invalid.",
        ComparisonErrorCode.InvalidFreshnessToken);

    private static readonly OperationError TargetInvalidError = OperationError.UnprocessableInput(
        "The selected comparison target is not supported.",
        ComparisonErrorCode.TargetInvalid);

    private static readonly ComparisonFreshnessCheck StaleCheck = new(ComparisonFreshnessState.Stale, null, null);

    private readonly IGitRepositoryInspector _repositoryInspector =
        repositoryInspector ?? throw new ArgumentNullException(nameof(repositoryInspector));

    private readonly IGitComparisonTargetDiscovery _targetDiscovery =
        targetDiscovery ?? throw new ArgumentNullException(nameof(targetDiscovery));

    private readonly IGitCommandRunner _commandRunner =
        commandRunner ?? throw new ArgumentNullException(nameof(commandRunner));

    private readonly ILogger<GitComparisonFreshnessChecker> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<ComparisonFreshnessCheck>> CheckAsync(
        string? path,
        string? target,
        string? freshnessToken,
        CancellationToken cancellationToken)
    {
        if (!ComparisonInputValidator.IsValidToken(freshnessToken))
        {
            this._logger.LogDebug("Rejected comparison freshness check: freshness token shape is not approved.");
            return InvalidFreshnessTokenError;
        }

        if (!ComparisonInputValidator.IsApprovedTargetShape(target))
        {
            this._logger.LogDebug("Rejected comparison freshness check: target shape is not approved.");
            return TargetInvalidError;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var startedAt = Stopwatch.GetTimestamp();
        using var deadline = new CancellationTokenSource(ComparisonLimits.FreshnessTimeout);
        using var actionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            deadline.Token);

        try
        {
            var repositoryResult = await this.InspectRepositoryAsync(
                path,
                startedAt,
                actionCancellation.Token);
            if (repositoryResult.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonFreshnessCheck>(repositoryResult);
            }

            var repository = repositoryResult.Data!;
            var targetsResult = await this._targetDiscovery.ListForRepositoryAsync(
                repository,
                null,
                null,
                null,
                startedAt,
                ComparisonLimits.FreshnessTimeout,
                actionCancellation.Token);
            if (targetsResult.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonFreshnessCheck>(targetsResult);
            }

            var selectedTarget = targetsResult.Data!.Targets.SingleOrDefault(
                candidate => StringComparer.Ordinal.Equals(candidate.FullName, target));
            if (selectedTarget is null)
            {
                return Result.Success(StaleCheck);
            }

            var checkFormatResult = await this.RunAsync(
                repository.CanonicalPath,
                startedAt,
                ["check-ref-format", target!],
                actionCancellation.Token);
            if (checkFormatResult.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonFreshnessCheck>(checkFormatResult);
            }

            var checkFormatOutput = checkFormatResult.Data!;
            if (GitOutputText.IsQuiet(checkFormatOutput, 1))
            {
                return Result.Success(StaleCheck);
            }

            if (!GitOutputText.IsQuiet(checkFormatOutput, 0))
            {
                return ComparisonInspectionErrors.InspectionFailed;
            }

            var targetRevisionResult = await this.RunAsync(
                repository.CanonicalPath,
                startedAt,
                ["rev-parse", "--verify", target + "^{commit}"],
                actionCancellation.Token);
            if (targetRevisionResult.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonFreshnessCheck>(targetRevisionResult);
            }

            if (GitOutputText.IsConfirmedMissingRevision(targetRevisionResult.Data!))
            {
                return Result.Success(StaleCheck);
            }

            var parsedTargetRevision = GitComparisonOutputParser.ParseSingleRevision(targetRevisionResult.Data!);
            if (parsedTargetRevision.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonFreshnessCheck>(parsedTargetRevision);
            }

            var statusResult = await this.RunAsync(
                repository.CanonicalPath,
                startedAt,
                GitComparisonCommandArguments.Status(),
                actionCancellation.Token);
            if (statusResult.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonFreshnessCheck>(statusResult);
            }

            var parsedStatus = GitComparisonOutputParser.ParseWorkingTree(statusResult.Data!);
            if (parsedStatus.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonFreshnessCheck>(parsedStatus);
            }

            var resolvedTarget = selectedTarget with { Revision = parsedTargetRevision.Data! };
            var currentToken = ComparisonFingerprint.CreateFreshnessToken(
                repository,
                resolvedTarget,
                targetsResult.Data.TargetSetToken,
                parsedStatus.Data!);
            var state = ComparisonInputValidator.TokensEqual(freshnessToken!, currentToken)
                ? ComparisonFreshnessState.Current
                : ComparisonFreshnessState.Stale;
            this._logger.LogInformation("Comparison freshness check for target {Target} resolved to {FreshnessState} in " +
                "{ElapsedMilliseconds:0.000} ms.", target, state, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
            var check = state == ComparisonFreshnessState.Current
                ? new ComparisonFreshnessCheck(ComparisonFreshnessState.Current, repository, parsedTargetRevision.Data)
                : StaleCheck;
            return Result.Success(check);
        }
        catch (OperationCanceledException) when (
            !cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            this._logger.LogWarning("Comparison freshness check for target {Target} timed out after {ElapsedMilliseconds:0.000} ms.", target,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
            return ComparisonInspectionErrors.TimedOut;
        }
    }

    /// <summary>
    ///     Inspects the selected repository with the time remaining in the freshness action.
    /// </summary>
    /// <param name="path">The selected repository directory path.</param>
    /// <param name="startedAt">The monotonic timestamp at which freshness checking began.</param>
    /// <param name="cancellationToken">
    ///     A <see cref="CancellationToken" /> to observe while waiting for the task to complete.
    /// </param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the repository descriptor.
    /// </returns>
    private async Task<Result<RepositoryDescriptor>> InspectRepositoryAsync(
        string? path,
        long startedAt,
        CancellationToken cancellationToken)
    {
        var remaining = Remaining(startedAt);
        return remaining <= TimeSpan.Zero
            ? ComparisonInspectionErrors.TimedOut
            : await this._repositoryInspector.InspectAsync(
                path,
                remaining,
                ComparisonInspectionErrors.Policy(),
                cancellationToken);
    }

    /// <summary>
    ///     Runs one fixed read-only comparison command with the action's remaining time and stream bounds.
    /// </summary>
    /// <param name="canonicalPath">The canonical repository root. Cannot be <see langword="null" />.</param>
    /// <param name="startedAt">The monotonic timestamp at which freshness checking began.</param>
    /// <param name="subcommandArguments">
    ///     The fixed Git subcommand arguments. Cannot be <see langword="null" />.
    /// </param>
    /// <param name="cancellationToken">
    ///     A <see cref="CancellationToken" /> to observe while waiting for the task to complete.
    /// </param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains bounded Git output.
    /// </returns>
    private Task<Result<GitCommandOutput>> RunAsync(
        string canonicalPath,
        long startedAt,
        IReadOnlyList<string> subcommandArguments,
        CancellationToken cancellationToken)
    {
        var remaining = Remaining(startedAt);
        if (remaining <= TimeSpan.Zero)
        {
            return Task.FromResult<Result<GitCommandOutput>>(ComparisonInspectionErrors.TimedOut);
        }

        return this._commandRunner.RunAsync(
            new GitCommand(
                GitComparisonCommandArguments.Direct(canonicalPath, subcommandArguments),
                remaining,
                ComparisonLimits.MaximumFactOutputBytes,
                ComparisonLimits.MaximumDiagnosticBytes,
                ComparisonInspectionErrors.Policy()),
            cancellationToken);
    }

    /// <summary>
    ///     Calculates the time remaining in the single freshness budget.
    /// </summary>
    /// <param name="startedAt">The monotonic timestamp at which freshness checking began.</param>
    /// <returns>The remaining duration, which can be nonpositive.</returns>
    private static TimeSpan Remaining(long startedAt) =>
        ComparisonLimits.FreshnessTimeout - Stopwatch.GetElapsedTime(startedAt);
}
