using System.Diagnostics;
using ChangeLens.Core.Analysis.ChangeAnatomy.Helpers;
using ChangeLens.Core.Analysis.ContextPolicy.Helpers;
using ChangeLens.Core.Analysis.ContextPolicy.Models;
using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Helpers;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Git.Constants;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.AnalysisRuns.Services;

/// <summary>
///     Reads the files of a completed run from its frozen snapshot manifest and Git objects.
/// </summary>
/// <remarks>
///     <para>
///         Content comes only from blob identifiers recorded in the run's manifest or cited by its reading model, so later
///         commits and working-tree edits never change what a read returns. Paths the analysis excludes are withheld, and
///         lines matching a secret pattern are replaced with a redaction marker.
///     </para>
///     <para>The host registers this service as scoped. It is not thread-safe.</para>
/// </remarks>
/// <param name="store">The analysis-run store. Cannot be <see langword="null" />.</param>
/// <param name="readerFactory">The frozen-snapshot reader factory. Cannot be <see langword="null" />.</param>
/// <param name="readerOptions">The configured analysis blob bound. Cannot be <see langword="null" />.</param>
/// <param name="contextPolicyOptions">The secret-scanning options. Cannot be <see langword="null" />.</param>
/// <param name="logger">The service logger. Cannot be <see langword="null" />.</param>
public sealed class RunFileAccessService(
    IAnalysisRunStore store,
    IFrozenGitTreeReaderFactory readerFactory,
    FrozenGitTreeReaderOptions readerOptions,
    ContextPolicyOptions contextPolicyOptions,
    ILogger<RunFileAccessService> logger) : IRunFileAccessService
{
    private readonly IAnalysisRunStore _store = store ?? throw new ArgumentNullException(nameof(store));
    private readonly IFrozenGitTreeReaderFactory _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
    private readonly FrozenGitTreeReaderOptions _readerOptions = readerOptions ?? throw new ArgumentNullException(nameof(readerOptions));
    private readonly ContextPolicyOptions _contextPolicyOptions =
        contextPolicyOptions ?? throw new ArgumentNullException(nameof(contextPolicyOptions));
    private readonly ILogger<RunFileAccessService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<RunChangedFile>>> ListChangedFilesAsync(Guid runId, CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var snapshotResult = await this.LoadSnapshotAsync(runId, cancellationToken);
        if (snapshotResult.IsFailure)
        {
            return Result.ErrorFromResult<IReadOnlyList<RunChangedFile>>(snapshotResult);
        }

        var files = snapshotResult.Data!.Manifest.Entries
            .Select(entry => new RunChangedFile(
                entry.Path, entry.OriginalPath, entry.Category, IsWithheld(entry.Path, entry.OriginalPath),
                ChangedFilePathRules.Classify(entry.Path)))
            .ToArray();
        this._logger.LogInformation(
            "Listed {FileCount} changed files for analysis run {RunId} in {ElapsedMilliseconds:0.000} ms.",
            files.Length, runId, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        return Result.Success<IReadOnlyList<RunChangedFile>>(files);
    }

    /// <inheritdoc />
    public async Task<Result<RunFileContent>> ReadFileAsync(
        Guid runId, string path, RunFileSide side, string? citedObjectId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);
        var startedAt = Stopwatch.GetTimestamp();
        var snapshotResult = await this.LoadSnapshotAsync(runId, cancellationToken);
        if (snapshotResult.IsFailure)
        {
            return Result.ErrorFromResult<RunFileContent>(snapshotResult);
        }

        var snapshot = snapshotResult.Data!;
        var entry = ResolveEntry(snapshot.Manifest.Entries, path, side);
        if (entry is null && citedObjectId is null)
        {
            return OperationError.NotFound("The file is not part of the analysis run.", AnalysisErrorCode.FileNotInRun);
        }

        var contentResult = await this.ReadSideAsync(snapshot, entry, path, side, citedObjectId, cancellationToken);
        if (contentResult.IsSuccess)
        {
            this._logger.LogInformation(
                "Read the {Side} side of a file for analysis run {RunId} with state {State} in {ElapsedMilliseconds:0.000} ms.",
                side, runId, contentResult.Data!.State, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        }

        return contentResult;
    }

    private async Task<Result<RunFileSnapshot>> LoadSnapshotAsync(Guid runId, CancellationToken cancellationToken)
    {
        var detailResult = await this._store.GetDetailAsync(runId, cancellationToken);
        if (detailResult.IsFailure)
        {
            return Result.ErrorFromResult<RunFileSnapshot>(detailResult);
        }

        var detail = detailResult.Data!;
        if (detail.State is not (AnalysisRunState.Completed or AnalysisRunState.CompletedWithLimitations))
        {
            return OperationError.Conflict("The analysis run has not completed.", AnalysisErrorCode.RunNotCompleted);
        }

        var manifestResult = await this._store.GetSnapshotManifestAsync(runId, cancellationToken);
        if (manifestResult.IsFailure)
        {
            return Result.ErrorFromResult<RunFileSnapshot>(manifestResult);
        }

        return manifestResult.Data is { } manifest
            ? new RunFileSnapshot(detail.Repository.CanonicalPath, manifest)
            : OperationError.Conflict("The analysis run has not completed.", AnalysisErrorCode.RunNotCompleted);
    }

    private async Task<Result<RunFileContent>> ReadSideAsync(
        RunFileSnapshot snapshot, SnapshotManifestEntry? entry, string path, RunFileSide side, string? citedObjectId,
        CancellationToken cancellationToken)
    {
        var outputPath = entry?.Path ?? path;
        var previousPath = entry?.OriginalPath;
        var objectId = entry is null ? citedObjectId! : side == RunFileSide.Before ? entry.MergeBaseObjectId : entry.HeadObjectId;
        var mode = entry is null ? null : side == RunFileSide.Before ? entry.MergeBaseEntryMode : entry.HeadEntryMode;
        RunFileContent WithoutText(RunFileState state, bool exceeded = false) =>
            new(outputPath, previousPath, entry?.Category, side, state, null, 0, null, exceeded);

        if (IsWithheld(outputPath, previousPath))
        {
            return WithoutText(RunFileState.Withheld);
        }

        if (mode == GitEntryModeConstants.Gitlink)
        {
            return WithoutText(RunFileState.Unavailable);
        }

        if (IsAbsent(objectId))
        {
            return WithoutText(RunFileState.Absent);
        }

        var readerResult = this._readerFactory.Open(snapshot.CanonicalPath, snapshot.Manifest, AnalysisRunLimits.FileAccessMaximumTextBytes);
        if (readerResult.IsFailure)
        {
            return Result.ErrorFromResult<RunFileContent>(readerResult);
        }

        var reader = readerResult.Data!;
        if (entry is null)
        {
            var listingResult = await reader.ListTreeAsync(cancellationToken);
            if (listingResult.IsFailure)
            {
                return IsStale(listingResult) ? WithoutText(RunFileState.Unavailable) : Result.ErrorFromResult<RunFileContent>(listingResult);
            }
        }

        var blobResult = await reader.ReadBlobAsync(objectId, cancellationToken);
        if (blobResult.IsFailure)
        {
            return IsStale(blobResult) ? WithoutText(RunFileState.Unavailable) : Result.ErrorFromResult<RunFileContent>(blobResult);
        }

        var blob = blobResult.Data!;
        var exceeded = blob.SizeInBytes > this._readerOptions.MaximumBlobBytes;
        if (blob.SkipReason is FrozenGitBlobSkipReason.Binary)
        {
            return WithoutText(RunFileState.Binary, exceeded);
        }

        if (blob.SkipReason is FrozenGitBlobSkipReason.TooLarge)
        {
            return WithoutText(RunFileState.TooLarge, exceeded);
        }

        IReadOnlyList<RunLineRange>? changedLines = null;
        if (side == RunFileSide.After)
        {
            var changedResult = await ReadChangedLinesAsync(reader, entry, blob.Lines.Count, cancellationToken);
            if (changedResult.IsFailure)
            {
                return Result.ErrorFromResult<RunFileContent>(changedResult);
            }

            changedLines = changedResult.Data;
        }

        var lines = blob.Lines.ToArray();
        var matches = ContextPolicySecretScanner.Scan(lines, this._contextPolicyOptions.MinimumSecretValueLength);
        foreach (var match in matches)
        {
            lines[match.LineIndex] = ContextPolicyRedactionMarker.Format(match.PatternName);
        }

        return new RunFileContent(
            outputPath, previousPath, entry?.Category, side, RunFileState.Available, string.Join('\n', lines), matches.Count, changedLines, exceeded);
    }

    private static async Task<Result<IReadOnlyList<RunLineRange>>> ReadChangedLinesAsync(
        IFrozenGitTreeReader reader, SnapshotManifestEntry? entry, int lineCount, CancellationToken cancellationToken)
    {
        if (entry is null)
        {
            return Result.Success<IReadOnlyList<RunLineRange>>([]);
        }

        if (IsAbsent(entry.MergeBaseObjectId) || entry.MergeBaseEntryMode == GitEntryModeConstants.Gitlink)
        {
            return Result.Success<IReadOnlyList<RunLineRange>>(lineCount == 0 ? [] : [new RunLineRange(1, lineCount)]);
        }

        var diffResult = await reader.ReadBlobDiffAsync(entry, cancellationToken);
        if (diffResult.IsFailure)
        {
            return Result.ErrorFromResult<IReadOnlyList<RunLineRange>>(diffResult);
        }

        var ranges = new List<RunLineRange>();
        foreach (var line in diffResult.Data!.AddedLines.Select(added => added.LineNumber).Order())
        {
            if (ranges.Count > 0 && ranges[^1].EndLine + 1 >= line)
            {
                ranges[^1] = ranges[^1] with { EndLine = Math.Max(ranges[^1].EndLine, line) };
            }
            else
            {
                ranges.Add(new RunLineRange(line, line));
            }
        }

        return Result.Success<IReadOnlyList<RunLineRange>>(ranges);
    }

    private static SnapshotManifestEntry? ResolveEntry(IReadOnlyList<SnapshotManifestEntry> entries, string path, RunFileSide side)
    {
        if (side == RunFileSide.After)
        {
            return entries.FirstOrDefault(entry => string.Equals(entry.Path, path, StringComparison.Ordinal));
        }

        return entries.FirstOrDefault(entry => string.Equals(entry.OriginalPath ?? entry.Path, path, StringComparison.Ordinal))
            ?? entries.FirstOrDefault(entry => string.Equals(entry.Path, path, StringComparison.Ordinal));
    }

    private static bool IsWithheld(string path, string? previousPath) =>
        ChangeAnatomyPathRules.ExclusionReason(path) is not null
        || (previousPath is not null && ChangeAnatomyPathRules.ExclusionReason(previousPath) is not null);

    private static bool IsAbsent(string objectId) => string.IsNullOrWhiteSpace(objectId) || objectId.All(static character => character == '0');

    private static bool IsStale(Result result) => result.Errors.Any(static error => error.Code == SnapshotErrorCode.StaleObject);
}
