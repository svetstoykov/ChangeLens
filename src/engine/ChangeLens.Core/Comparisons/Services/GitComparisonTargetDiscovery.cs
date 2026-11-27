using System.Diagnostics;
using ChangeLens.Core.Comparisons.Constants;
using ChangeLens.Core.Comparisons.Helpers;
using ChangeLens.Core.Comparisons.Interfaces;
using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.Git.Helpers;
using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Core.Git.Models;
using ChangeLens.Core.Repositories.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Comparisons.Services;

/// <summary>
///     Discovers supported local and cached remote-tracking comparison targets.
/// </summary>
/// <remarks>
///     <para>
///         The Engine registers this service as scoped. It serves one request and does not need to be thread-safe.
///     </para>
///     <para>
///         Discovery inspects local Git metadata only and applies one shared deadline to repository and ref facts.
///     </para>
/// </remarks>
/// <param name="repositoryInspector">The repository inspection service. Cannot be <see langword="null" />.</param>
/// <param name="commandRunner">The controlled Git process boundary. Cannot be <see langword="null" />.</param>
/// <param name="logger">The logger for discovery outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="repositoryInspector" /> is <see langword="null" />.
///     -or-
///     <paramref name="commandRunner" /> is <see langword="null" />.
///     -or-
///     <paramref name="logger" /> is <see langword="null" />.
/// </exception>
public sealed class GitComparisonTargetDiscovery(
    IGitRepositoryInspector repositoryInspector,
    IGitCommandRunner commandRunner,
    ILogger<GitComparisonTargetDiscovery> logger)
    : IGitComparisonTargetDiscovery
{
    private static readonly OperationError TargetsChangedError = OperationError.Conflict(
        "Comparison targets changed. Reload the target list.",
        ComparisonErrorCode.TargetsChanged);

    private static readonly OperationError InvalidPageError = OperationError.Validation(
        "The target page request is invalid.",
        ComparisonErrorCode.InvalidTargetPage);

    private readonly IGitRepositoryInspector _repositoryInspector =
        repositoryInspector ?? throw new ArgumentNullException(nameof(repositoryInspector));

    private readonly IGitCommandRunner _commandRunner =
        commandRunner ?? throw new ArgumentNullException(nameof(commandRunner));

    private readonly ILogger<GitComparisonTargetDiscovery> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<ComparisonTargetSet>> ListAsync(
        string? path,
        string? query,
        string? after,
        string? targetSetToken,
        CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var requestValidation = ValidateRequest(query, after, targetSetToken);
        if (requestValidation.IsFailure)
        {
            return Result.ErrorFromResult<ComparisonTargetSet>(requestValidation);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var remaining = Remaining(startedAt, ComparisonLimits.TargetDiscoveryTimeout);
        if (remaining <= TimeSpan.Zero)
        {
            return TimedOut();
        }

        using var deadline = new CancellationTokenSource(remaining);
        using var actionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            deadline.Token);

        try
        {
            var repositoryResult = await this._repositoryInspector.InspectAsync(
                path,
                remaining,
                ComparisonInspectionErrors.Policy(),
                actionCancellation.Token);
            if (repositoryResult.IsFailure)
            {
                return Result.ErrorFromResult<ComparisonTargetSet>(repositoryResult);
            }

            return await this.ListForRepositoryAsync(
                repositoryResult.Data!,
                query,
                after,
                targetSetToken,
                startedAt,
                ComparisonLimits.TargetDiscoveryTimeout,
                actionCancellation.Token);
        }
        catch (OperationCanceledException) when (
            !cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            return TimedOut();
        }
    }

    /// <inheritdoc />
    public async Task<Result<ComparisonTargetSet>> ListForRepositoryAsync(
        RepositoryDescriptor repository,
        string? query,
        string? after,
        string? targetSetToken,
        long startedAt,
        TimeSpan totalBudget,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(totalBudget, TimeSpan.Zero);
        var requestValidation = ValidateRequest(query, after, targetSetToken);
        if (requestValidation.IsFailure)
        {
            return Result.ErrorFromResult<ComparisonTargetSet>(requestValidation);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var remaining = Remaining(startedAt, totalBudget);
        if (remaining <= TimeSpan.Zero)
        {
            return TimedOut();
        }

        var commandResult = await this._commandRunner.RunAsync(
            new GitCommand(
                [
                    "-C",
                    repository.CanonicalPath,
                    "-c",
                    "diff.external=",
                    "-c",
                    "diff.trustExitCode=false",
                    "for-each-ref",
                    "--format=%(refname)%00%(objectname)%00%(objecttype)%00%(symref)%00%(upstream:remotename)%00",
                    "refs/heads",
                    "refs/remotes",
                ],
                remaining,
                ComparisonLimits.MaximumFactOutputBytes,
                ComparisonLimits.MaximumDiagnosticBytes,
                ComparisonInspectionErrors.Policy()),
            cancellationToken);
        if (commandResult.IsFailure)
        {
            return Result.ErrorFromResult<ComparisonTargetSet>(commandResult);
        }

        var parseResult = GitComparisonOutputParser.ParseTargetRecords(commandResult.Data!);
        if (parseResult.IsFailure)
        {
            return Result.ErrorFromResult<ComparisonTargetSet>(parseResult);
        }

        var discovered = Discover(repository, parseResult.Data!);
        var token = ComparisonFingerprint.CreateTargetSetToken(
            repository.CanonicalPath,
            query,
            discovered.Targets,
            discovered.UnsupportedTargetCount);

        if (targetSetToken is not null &&
            !ComparisonInputValidator.TokensEqual(targetSetToken, token))
        {
            this._logger.LogWarning("Comparison target set changed since the caller's cached token was issued.");
            return TargetsChangedError;
        }

        var filtered = query is null
            ? discovered.Targets
            : discovered.Targets
                .Where(target => target.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToArray();

        IReadOnlyList<ComparisonTargetDescriptor> page = filtered;
        if (after is not null)
        {
            var cursorIndex = IndexOfFullName(filtered, after);
            if (cursorIndex < 0)
            {
                return InvalidPageError;
            }

            page = filtered.Skip(cursorIndex + 1).ToArray();
        }

        var suggestion = query is null && after is null
            ? discovered.SuggestedTarget
            : null;
        this._logger.LogInformation(
            "Discovered {TargetCount} comparison targets ({ReturnedTargetCount} returned, {UnsupportedTargetCount} unsupported) " +
            "for repository {RepositoryName} in {ElapsedMilliseconds:0.000} ms.",
            discovered.Targets.Count, page.Count, discovered.UnsupportedTargetCount, repository.Name,
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        return Result.Success(
            new ComparisonTargetSet(
                page,
                suggestion,
                token,
                discovered.UnsupportedTargetCount)
            {
                UnpagedTargets = filtered,
            });
    }

    private static Result ValidateRequest(
        string? query,
        string? after,
        string? targetSetToken)
    {
        if (query is not null &&
            (query.Contains('\0') ||
             !UnicodeScalars.HasAtMost(query, ComparisonLimits.MaximumQueryScalars)))
        {
            return Result.Fail(
                OperationError.Validation(
                    "The target query is invalid.",
                    ComparisonErrorCode.InvalidTargetQuery));
        }

        if ((after is null) != (targetSetToken is null) ||
            after is not null && !ComparisonInputValidator.IsValidCursor(after) ||
            targetSetToken is not null && !ComparisonInputValidator.IsValidToken(targetSetToken))
        {
            return Result.Fail(InvalidPageError);
        }

        return Result.Success();
    }

    private static (
        IReadOnlyList<ComparisonTargetDescriptor> Targets,
        ComparisonTargetDescriptor? SuggestedTarget,
        int UnsupportedTargetCount) Discover(
        RepositoryDescriptor repository,
        IReadOnlyList<GitComparisonTargetRecord> records)
    {
        var targets = new List<ComparisonTargetDescriptor>();
        var symbolicDefaults = new Dictionary<string, string>(StringComparer.Ordinal);
        var unsupportedTargetCount = 0;
        string? configuredRemote = null;
        var currentFullName = repository.Head is BranchRepositoryHead branch
            ? "refs/heads/" + branch.Name
            : null;

        foreach (var record in records)
        {
            if (!UnicodeScalars.HasAtMost(record.FullName, ComparisonLimits.MaximumRefScalars))
            {
                unsupportedTargetCount++;
                continue;
            }

            if (TryReadSymbolicRemoteDefault(record, out var remoteName))
            {
                symbolicDefaults[remoteName] = record.SymbolicTarget!;
                continue;
            }

            if (record.ObjectType != "commit" || record.SymbolicTarget is not null)
            {
                unsupportedTargetCount++;
                continue;
            }

            if (record.FullName.StartsWith("refs/heads/", StringComparison.Ordinal))
            {
                if (record.FullName == currentFullName)
                {
                    configuredRemote = record.UpstreamRemote;
                    continue;
                }

                targets.Add(
                    new ComparisonTargetDescriptor(
                        ComparisonTargetKind.Local,
                        record.FullName["refs/heads/".Length..],
                        record.FullName,
                        record.Revision));
                continue;
            }

            if (record.FullName.StartsWith("refs/remotes/", StringComparison.Ordinal) &&
                record.FullName["refs/remotes/".Length..].Contains('/'))
            {
                targets.Add(
                    new ComparisonTargetDescriptor(
                        ComparisonTargetKind.RemoteTracking,
                        record.FullName["refs/remotes/".Length..],
                        record.FullName,
                        record.Revision));
                continue;
            }

            unsupportedTargetCount++;
        }

        var orderedTargets = targets
            .OrderBy(target => target.Kind)
            .ThenBy(target => target.FullName, StringComparer.Ordinal)
            .ToArray();
        var byFullName = orderedTargets.ToDictionary(
            target => target.FullName,
            StringComparer.Ordinal);
        var suggested = ResolveSuggestedTarget(
            configuredRemote,
            symbolicDefaults,
            byFullName);
        return (orderedTargets, suggested, unsupportedTargetCount);
    }

    private static ComparisonTargetDescriptor? ResolveSuggestedTarget(
        string? configuredRemote,
        IReadOnlyDictionary<string, string> symbolicDefaults,
        IReadOnlyDictionary<string, ComparisonTargetDescriptor> targets)
    {
        if (configuredRemote is not null &&
            TryResolveDefault(configuredRemote, symbolicDefaults, targets, out var configured))
        {
            return configured;
        }

        return configuredRemote != "origin" &&
               TryResolveDefault("origin", symbolicDefaults, targets, out var origin)
            ? origin
            : null;
    }

    private static bool TryResolveDefault(
        string remoteName,
        IReadOnlyDictionary<string, string> symbolicDefaults,
        IReadOnlyDictionary<string, ComparisonTargetDescriptor> targets,
        out ComparisonTargetDescriptor? target)
    {
        target = null;
        return symbolicDefaults.TryGetValue(remoteName, out var symbolicTarget) &&
               symbolicTarget.StartsWith(
                   $"refs/remotes/{remoteName}/",
                   StringComparison.Ordinal) &&
               targets.TryGetValue(symbolicTarget, out target);
    }

    private static bool TryReadSymbolicRemoteDefault(
        GitComparisonTargetRecord record,
        out string remoteName)
    {
        remoteName = string.Empty;
        if (record.ObjectType != "commit" ||
            record.SymbolicTarget is null ||
            !record.FullName.StartsWith("refs/remotes/", StringComparison.Ordinal) ||
            !record.FullName.EndsWith("/HEAD", StringComparison.Ordinal))
        {
            return false;
        }

        var suffix = record.FullName["refs/remotes/".Length..];
        remoteName = suffix[..^"/HEAD".Length];
        return remoteName.Length > 0 && !remoteName.Contains('/');
    }

    private static int IndexOfFullName(
        IReadOnlyList<ComparisonTargetDescriptor> targets,
        string fullName)
    {
        for (var index = 0; index < targets.Count; index++)
        {
            if (targets[index].FullName == fullName)
            {
                return index;
            }
        }

        return -1;
    }

    private static TimeSpan Remaining(
        long startedAt,
        TimeSpan totalBudget) =>
        totalBudget - Stopwatch.GetElapsedTime(startedAt);

    private static Result<ComparisonTargetSet> TimedOut() => ComparisonInspectionErrors.TimedOut;
}
