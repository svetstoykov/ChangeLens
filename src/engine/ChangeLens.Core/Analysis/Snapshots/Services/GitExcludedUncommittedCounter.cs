using System.Diagnostics;
using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Comparisons.Helpers;
using ChangeLens.Core.Comparisons.Interfaces;
using ChangeLens.Core.Git.Constants;
using ChangeLens.Core.Git.Helpers;
using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Core.Git.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Analysis.Snapshots.Services;

/// <summary>
///     Recounts excluded uncommitted file lineages with one fresh working-tree status read.
/// </summary>
/// <remarks>
///     The Engine registers this service as scoped. It serves one analysis run and does not need to be thread-safe.
/// </remarks>
/// <param name="commandRunner">The controlled Git process boundary. Cannot be <see langword="null" />.</param>
/// <param name="fileSummaryComposer">The comparison file-summary composer. Cannot be <see langword="null" />.</param>
/// <param name="logger">The logger for recount outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="commandRunner" />, <paramref name="fileSummaryComposer" />, or <paramref name="logger" /> is
///     <see langword="null" />.
/// </exception>
public sealed class GitExcludedUncommittedCounter(
    IGitCommandRunner commandRunner,
    IComparisonFileSummaryComposer fileSummaryComposer,
    ILogger<GitExcludedUncommittedCounter> logger) : IExcludedUncommittedCounter
{
    private static readonly OperationError TimedOutError = OperationError.Timeout(
        "The uncommitted recount exceeded its allowed time.", SnapshotErrorCode.CaptureFailed);

    private static readonly OperationError TooLargeError = OperationError.UnprocessableInput(
        "The uncommitted recount exceeds the supported limit.", SnapshotErrorCode.CaptureFailed);

    private static readonly OperationError CountFailedError = OperationError.ExternalDependencyFailure(
        "The uncommitted recount could not read the working tree.", SnapshotErrorCode.CaptureFailed);

    private readonly IGitCommandRunner _commandRunner = commandRunner ?? throw new ArgumentNullException(nameof(commandRunner));

    private readonly IComparisonFileSummaryComposer _fileSummaryComposer =
        fileSummaryComposer ?? throw new ArgumentNullException(nameof(fileSummaryComposer));

    private readonly ILogger<GitExcludedUncommittedCounter> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<ExcludedUncommittedCounts>> CountAsync(
        string canonicalPath,
        IReadOnlyList<SnapshotManifestEntry> committedEntries,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(canonicalPath);
        ArgumentNullException.ThrowIfNull(committedEntries);

        cancellationToken.ThrowIfCancellationRequested();
        var startedAt = Stopwatch.GetTimestamp();
        using var deadline = new CancellationTokenSource(SnapshotLimits.CaptureTimeout);
        using var actionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);

        try
        {
            var remaining = GitActionBudget.Remaining(startedAt, SnapshotLimits.CaptureTimeout);
            if (remaining <= TimeSpan.Zero)
            {
                return TimedOutError;
            }

            var statusResult = await this._commandRunner.RunAsync(
                new GitCommand(
                    GitComparisonCommandArguments.Direct(canonicalPath, GitComparisonCommandArguments.Status()),
                    remaining,
                    SnapshotLimits.MaximumCaptureOutputBytes,
                    SnapshotLimits.MaximumDiagnosticBytes,
                    CountErrors()),
                actionCancellation.Token);
            if (statusResult.IsFailure)
            {
                return Result.ErrorFromResult<ExcludedUncommittedCounts>(statusResult);
            }

            var parsedWorkingTree = GitComparisonOutputParser.ParseWorkingTree(statusResult.Data!);
            if (parsedWorkingTree.IsFailure)
            {
                this._logger.LogWarning(
                    "The uncommitted recount could not parse working-tree status output with errors {ErrorCodes}.",
                    parsedWorkingTree.Errors.Select(error => error.Code));
                return CountFailedError;
            }

            var records = ComparisonFileRecordComposer.Compose(
                committedEntries.Select(ToCommittedRecord).ToArray(),
                parsedWorkingTree.Data!);
            var summaryResult = this._fileSummaryComposer.Compose(records);
            if (summaryResult.IsFailure)
            {
                return Result.ErrorFromResult<ExcludedUncommittedCounts>(summaryResult);
            }

            var summary = summaryResult.Data!;
            this._logger.LogInformation(
                "Recounted {ExcludedUncommittedTotal} excluded uncommitted lineage(s) in {ElapsedMilliseconds:0.000} ms.",
                summary.UncommittedFileTotal, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
            return Result.Success(new ExcludedUncommittedCounts(summary.UncommittedFileTotal, summary.StagedFileCount,
                summary.UnstagedFileCount, summary.UntrackedFileCount, summary.ConflictedFileCount));
        }
        catch (OperationCanceledException) when (
            !cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            this._logger.LogWarning(
                "The uncommitted recount timed out after {ElapsedMilliseconds:0.000} ms.",
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
            return TimedOutError;
        }
    }

    private static GitComparisonFileRecord ToCommittedRecord(SnapshotManifestEntry entry) =>
        new(entry.Path, entry.OriginalPath, entry.MergeBaseEntryMode, entry.HeadEntryMode, entry.MergeBaseObjectId,
            entry.HeadObjectId, entry.Category switch
            {
                SnapshotChangeCategory.Added => GitRawDiffStatus.Added,
                SnapshotChangeCategory.Deleted => GitRawDiffStatus.Deleted,
                SnapshotChangeCategory.Modified => GitRawDiffStatus.Modified,
                SnapshotChangeCategory.Renamed => GitRawDiffStatus.Renamed,
                SnapshotChangeCategory.TypeChanged => GitRawDiffStatus.TypeChanged,
                _ => throw new ArgumentOutOfRangeException(nameof(entry), entry.Category, "The snapshot category is not supported."),
            });

    private static GitCommandErrorPolicy CountErrors() => new(TimedOutError, TooLargeError, CountFailedError);
}
