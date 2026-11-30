using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Git.Helpers;
using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Analysis.Snapshots.Services;

/// <summary>
///     Creates readers whose Git operations are scoped to one captured snapshot.
/// </summary>
/// <param name="commandRunner">The binary-safe installed Git command runner. Cannot be <see langword="null" />.</param>
/// <param name="options">The configured frozen-read bounds. Cannot be <see langword="null" />.</param>
/// <param name="loggerFactory">The logger factory for frozen-read outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="commandRunner" />, <paramref name="options" />, or <paramref name="loggerFactory" /> is
///     <see langword="null" />.
/// </exception>
public sealed class FrozenGitTreeReaderFactory(
    IGitBinaryCommandRunner commandRunner,
    FrozenGitTreeReaderOptions options,
    ILoggerFactory loggerFactory) : IFrozenGitTreeReaderFactory
{
    private readonly IGitBinaryCommandRunner _commandRunner = commandRunner ?? throw new ArgumentNullException(nameof(commandRunner));
    private readonly FrozenGitTreeReaderOptions _options = options ?? throw new ArgumentNullException(nameof(options));
    private readonly ILoggerFactory _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));

    /// <inheritdoc />
    public Result<IFrozenGitTreeReader> Open(
        string canonicalPath,
        SnapshotManifest snapshot) =>
        this.Open(canonicalPath, snapshot, this._options.MaximumBlobBytes);

    /// <inheritdoc />
    public Result<IFrozenGitTreeReader> Open(
        string canonicalPath,
        SnapshotManifest snapshot,
        int maximumBlobBytes)
    {
        ArgumentNullException.ThrowIfNull(canonicalPath);
        ArgumentNullException.ThrowIfNull(snapshot);
        var readerOptions = new FrozenGitTreeReaderOptions
        {
            MaximumBlobBytes = maximumBlobBytes,
            MaximumTreeFiles = this._options.MaximumTreeFiles,
            MaximumHistoryCommits = this._options.MaximumHistoryCommits,
            MaximumHistoryPathsPerCommit = this._options.MaximumHistoryPathsPerCommit,
            CommandTimeout = this._options.CommandTimeout,
        };

        var expectedLength = snapshot.HeadRevision?.Length ?? 0;
        if (string.IsNullOrWhiteSpace(canonicalPath)
            || canonicalPath.Contains('\0')
            || !IsRevision(snapshot.TargetRevision, expectedLength)
            || !IsRevision(snapshot.HeadRevision!, expectedLength)
            || !IsRevision(snapshot.MergeBaseRevision, expectedLength)
            || snapshot.Entries.Any(entry => !IsObjectIdentity(entry.MergeBaseObjectId, expectedLength)
                || !IsObjectIdentity(entry.HeadObjectId, expectedLength))
            || !ArePositive(readerOptions))
        {
            return OperationError.Validation(
                "The captured snapshot cannot be opened for frozen Git reads.",
                SnapshotErrorCode.InvalidSnapshot);
        }

        return Result.Success<IFrozenGitTreeReader>(
            new FrozenGitTreeReader(
                this._commandRunner,
                canonicalPath,
                snapshot,
                readerOptions,
                this._loggerFactory.CreateLogger<FrozenGitTreeReader>()));
    }

    private static bool ArePositive(FrozenGitTreeReaderOptions options) =>
        options.MaximumBlobBytes > 0
        && options.MaximumTreeFiles > 0
        && options.MaximumHistoryCommits > 0
        && options.MaximumHistoryPathsPerCommit > 0
        && options.CommandTimeout > TimeSpan.Zero;

    private static bool IsRevision(string value, int expectedLength) =>
        IsHexIdentity(value, expectedLength)
        && value.Any(static character => character != '0');

    private static bool IsObjectIdentity(string value, int expectedLength) =>
        IsHexIdentity(value, expectedLength);

    private static bool IsHexIdentity(string value, int expectedLength) =>
        expectedLength is 40 or 64
        && !string.IsNullOrWhiteSpace(value)
        && value.Length == expectedLength
        && GitObjectId.IsSupported(value);
}
