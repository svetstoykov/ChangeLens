using System.Diagnostics;
using System.Security.Cryptography;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Infrastructure.ProviderSettings.Services;

/// <summary>
///     Stores the single active AI provider profile as a user-only JSON file in the local-state folder.
/// </summary>
/// <remarks>
///     <para>
///         A write stages the serialized profile in a temporary file in the same folder, flushes it, and moves it over the
///         profile, so a failed save leaves the previous profile intact. On Unix the temporary file is created with mode
///         <c>0600</c>. The store never reads, imports, overwrites, or deletes the legacy API-key file.
///     </para>
///     <para>The Engine registers this implementation as scoped. It is stateless and safe for concurrent use.</para>
/// </remarks>
public sealed class FileProviderProfileStore : IProviderProfileStore
{
    private readonly string _directoryPath;
    private readonly string _profilePath;
    private readonly ILogger<FileProviderProfileStore> _logger;
    private readonly Action<string, string> _moveFile;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FileProviderProfileStore" /> class.
    /// </summary>
    /// <param name="directoryPath">The local-state folder that holds the profile. Cannot be blank.</param>
    /// <param name="logger">The provider profile persistence logger. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentException"><paramref name="directoryPath" /> is empty or whitespace.</exception>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="directoryPath" /> is <see langword="null" />.
    ///     -or-
    ///     <paramref name="logger" /> is <see langword="null" />.
    /// </exception>
    public FileProviderProfileStore(string directoryPath, ILogger<FileProviderProfileStore> logger)
        : this(directoryPath, logger, static (source, destination) => File.Move(source, destination, overwrite: true))
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="FileProviderProfileStore" /> class with a replace operation.
    /// </summary>
    /// <remarks>
    ///     The replace operation is injected so a test can observe or fail the final replacement step.
    /// </remarks>
    /// <param name="directoryPath">The local-state folder that holds the profile. Cannot be blank.</param>
    /// <param name="logger">The provider profile persistence logger. Cannot be <see langword="null" />.</param>
    /// <param name="moveFile">The operation that moves the temporary file over the profile. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentException"><paramref name="directoryPath" /> is empty or whitespace.</exception>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="directoryPath" /> is <see langword="null" />.
    ///     -or-
    ///     <paramref name="logger" /> is <see langword="null" />.
    ///     -or-
    ///     <paramref name="moveFile" /> is <see langword="null" />.
    /// </exception>
    internal FileProviderProfileStore(
        string directoryPath,
        ILogger<FileProviderProfileStore> logger,
        Action<string, string> moveFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(moveFile);

        this._directoryPath = Path.GetFullPath(directoryPath);
        this._profilePath = Path.Combine(this._directoryPath, ProviderSettingsStoreConstants.ProfileFileName);
        this._logger = logger;
        this._moveFile = moveFile;
    }

    /// <inheritdoc />
    public async Task<Result<ProviderProfile?>> ReadAsync(CancellationToken cancellationToken)
    {
        var stateResult = await this.ReadStateAsync(cancellationToken);
        if (stateResult.IsFailure)
        {
            return Result.ErrorFromResult<ProviderProfile?>(stateResult);
        }

        var state = stateResult.Data!;
        return state.Kind switch
        {
            ProviderProfileStateKind.Absent => Result.Success<ProviderProfile?>(null),
            ProviderProfileStateKind.Configured => Result.Success<ProviderProfile?>(state.Profile!),
            _ => OperationError.UnprocessableInput(
                "The provider profile is not readable.",
                ProviderSettingsErrorCode.Unreadable),
        };
    }

    /// <inheritdoc />
    public async Task<Result<ProviderProfileState>> ReadStateAsync(CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await using var stream = new FileStream(
                this._profilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                ProviderSettingsStoreConstants.FileBufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var content = new MemoryStream();
            var buffer = new byte[ProviderSettingsStoreConstants.FileBufferSize];
            var total = 0;
            while (true)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(), cancellationToken);
                if (read == 0)
                {
                    break;
                }

                hash.AppendData(buffer, 0, read);
                total += read;
                if (total <= ProviderSettingsConstants.MaximumProfileBytes)
                {
                    content.Write(buffer, 0, read);
                }
            }

            var recoveryRevision = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            if (total == 0 || total > ProviderSettingsConstants.MaximumProfileBytes)
            {
                return this.UnreadableState(recoveryRevision, startedAt);
            }

            var profileResult = ProviderProfileJson.Read(content.GetBuffer().AsMemory(0, total));
            if (profileResult.IsFailure)
            {
                return this.UnreadableState(recoveryRevision, startedAt);
            }

            this.LogOutcome("Read", "found", startedAt);
            return Result.Success(new ProviderProfileState(ProviderProfileStateKind.Configured, profileResult.Data));
        }
        catch (FileNotFoundException)
        {
            this.LogOutcome("Read", "absent", startedAt);
            return Result.Success(new ProviderProfileState(ProviderProfileStateKind.Absent));
        }
        catch (DirectoryNotFoundException exception)
        {
            this._logger.LogDebug(exception, "Provider profile file read failed.");
            this.LogOutcome("Read", "storageFailure", startedAt, LogLevel.Warning);
            return StorageFailure<ProviderProfileState>();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this._logger.LogDebug(exception, "Provider profile file read failed.");
            this.LogOutcome("Read", "storageFailure", startedAt, LogLevel.Warning);
            return StorageFailure<ProviderProfileState>();
        }
    }

    /// <inheritdoc />
    public async Task<Result> WriteAsync(ProviderProfile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var startedAt = Stopwatch.GetTimestamp();
        var validation = ProviderProfileValidator.Validate(profile);
        if (validation.IsFailure)
        {
            this.LogOutcome("Wrote", "invalidProfile", startedAt, LogLevel.Warning);
            return validation;
        }

        var content = ProviderProfileJson.Serialize(profile);
        if (content.Length > ProviderSettingsConstants.MaximumProfileBytes)
        {
            this.LogOutcome("Wrote", "profileTooLarge", startedAt, LogLevel.Warning);
            return Result.Fail(
                OperationError.Validation(
                    "The provider profile exceeds the 8192-byte limit.",
                    ProviderSettingsErrorCode.ProfileTooLarge));
        }

        var temporaryPath = string.Empty;
        var replaced = false;
        try
        {
            Directory.CreateDirectory(this._directoryPath);
            var temporaryFileName = ProviderSettingsStoreConstants.TemporaryFileNamePrefix
                + Guid.NewGuid().ToString("N")
                + ProviderSettingsStoreConstants.TemporaryFileNameSuffix;
            temporaryPath = Path.Combine(this._directoryPath, temporaryFileName);
            await using (var stream = new FileStream(temporaryPath, CreateTemporaryFileOptions()))
            {
                await stream.WriteAsync(content, cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            this._moveFile(temporaryPath, this._profilePath);
            replaced = true;
            this.LogOutcome("Wrote", "saved", startedAt);
            return Result.Success();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this._logger.LogDebug(exception, "Provider profile file write failed.");
            this.LogOutcome("Wrote", "storageFailure", startedAt, LogLevel.Warning);
            return StorageFailure();
        }
        finally
        {
            if (!replaced && temporaryPath.Length > 0)
            {
                DeleteTemporaryFile(temporaryPath);
            }
        }
    }

    /// <inheritdoc />
    public Task<Result> RemoveAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            File.Delete(this._profilePath);
            this.LogOutcome("Removed", "removed", startedAt);
            return Task.FromResult(Result.Success());
        }
        catch (DirectoryNotFoundException)
        {
            this.LogOutcome("Removed", "absent", startedAt);
            return Task.FromResult(Result.Success());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this._logger.LogDebug(exception, "Provider profile file removal failed.");
            this.LogOutcome("Removed", "storageFailure", startedAt, LogLevel.Warning);
            return Task.FromResult(StorageFailure());
        }
    }

    private static FileStreamOptions CreateTemporaryFileOptions()
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
        };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = ProviderSettingsStoreConstants.UnixProfileFileMode;
        }

        return options;
    }

    private static void DeleteTemporaryFile(string temporaryPath)
    {
        try
        {
            File.Delete(temporaryPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The previous profile is already intact; a temporary file that cannot be removed remains.
        }
    }

    private static Result StorageFailure() =>
        Result.Fail(
            OperationError.ExternalDependencyFailure(
                "The provider profile file could not be accessed.",
                ProviderSettingsErrorCode.StorageFailure));

    private static Result<T> StorageFailure<T>() =>
        OperationError.ExternalDependencyFailure(
            "The provider profile file could not be accessed.",
            ProviderSettingsErrorCode.StorageFailure);

    private void LogOutcome(string operation, string outcome, long startedAt, LogLevel level = LogLevel.Information) =>
        this._logger.Log(
            level,
            "{Operation} the provider profile with outcome {Outcome} in {ElapsedMilliseconds:0.000} ms.",
            operation,
            outcome,
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

    private Result<ProviderProfileState> UnreadableState(string recoveryRevision, long startedAt)
    {
        this.LogOutcome("Read", "unreadable", startedAt, LogLevel.Warning);
        return Result.Success(
            new ProviderProfileState(ProviderProfileStateKind.Unreadable, RecoveryRevision: recoveryRevision));
    }
}
