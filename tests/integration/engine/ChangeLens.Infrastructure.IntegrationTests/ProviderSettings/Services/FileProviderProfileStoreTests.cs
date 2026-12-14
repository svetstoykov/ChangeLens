using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using ChangeLens.Infrastructure.ProviderSettings.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Xunit.Sdk;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Services;

/// <summary>
///     Verifies the file-backed provider profile store against a temporary local-state folder.
/// </summary>
public sealed class FileProviderProfileStoreTests
{
    /// <summary>
    ///     Verifies every provider, including local without a key, round trips through the stored file.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task WriteAndRead_RoundTripsEveryProvider()
    {
        using var directory = new TemporaryDirectory();
        var stateDirectory = Path.Combine(directory.DirectoryPath, "state");
        var store = CreateStore(stateDirectory);
        ProviderProfile[] profiles =
        [
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider),
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.AnthropicProvider),
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.GeminiProvider),
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.DeepSeekProvider),
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenRouterProvider),
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenCodeProvider),
            ProviderProfileFixtures.CreateLocalProfile(),
        ];

        foreach (var profile in profiles)
        {
            var write = await store.WriteAsync(profile, TestContext.Current.CancellationToken);
            var read = await store.ReadAsync(TestContext.Current.CancellationToken);

            Assert.True(write.IsSuccess);
            Assert.True(read.IsSuccess);
            Assert.Equal(profile, read.Data);
        }

        Assert.Equal([ProviderProfileFixtures.ProfilePath(stateDirectory)], Directory.GetFiles(stateDirectory));
    }

    /// <summary>
    ///     Verifies a missing file is absent and a missing folder is a storage failure.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Read_MissingFileIsAbsentAndMissingFolderIsStorageFailure()
    {
        using var directory = new TemporaryDirectory();
        var absent = await CreateStore(directory.DirectoryPath).ReadAsync(TestContext.Current.CancellationToken);
        var missingFolder = await CreateStore(Path.Combine(directory.DirectoryPath, "missing"))
            .ReadAsync(TestContext.Current.CancellationToken);

        Assert.True(absent.IsSuccess);
        Assert.Null(absent.Data);
        AssertFailure(missingFolder, ErrorType.ExternalDependencyFailure, ProviderSettingsErrorCode.StorageFailure);
    }

    /// <summary>
    ///     Verifies invalid JSON, unknown and duplicate properties, version 2, an invalid connection pair, an
    ///     oversized file, and maxOutputTokens above contextWindowTokens all read as unreadable.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Read_UnreadableFilesReturnUnreadable()
    {
        string[] documents =
        [
            ProviderProfileFixtures.InvalidJsonDocument,
            ProviderProfileFixtures.UnknownPropertyDocument,
            ProviderProfileFixtures.DuplicatePropertyDocument,
            ProviderProfileFixtures.VersionTwoDocument,
            ProviderProfileFixtures.InvalidConnectionDocument,
            ProviderProfileFixtures.MaxOutputAboveContextDocument,
            ProviderProfileFixtures.ValidHostedDocument + new string(' ', ProviderSettingsConstants.MaximumProfileBytes),
        ];

        foreach (var document in documents)
        {
            var result = await ReadDocumentAsync(document);

            AssertFailure(result, ErrorType.UnprocessableInput, ProviderSettingsErrorCode.Unreadable);
        }
    }

    /// <summary>
    ///     Verifies a permission-limited profile reads as a storage failure.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Read_PermissionFailureReturnsStorageFailure()
    {
        if (OperatingSystem.IsWindows())
        {
            throw SkipException.ForSkip("The integration fixture cannot reliably deny file access on Windows.");
        }

        using var directory = new TemporaryDirectory();
        var store = CreateStore(directory.DirectoryPath);
        var profilePath = ProviderProfileFixtures.ProfilePath(directory.DirectoryPath);
        Assert.True((await store.WriteAsync(
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider),
            TestContext.Current.CancellationToken)).IsSuccess);
        File.SetUnixFileMode(profilePath, UnixFileMode.UserWrite);

        try
        {
            try
            {
                using var probe = File.Open(profilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }
            catch (UnauthorizedAccessException)
            {
                var result = await store.ReadAsync(TestContext.Current.CancellationToken);

                AssertFailure(result, ErrorType.ExternalDependencyFailure, ProviderSettingsErrorCode.StorageFailure);
                return;
            }

            throw SkipException.ForSkip("The current process retained read access to the permission-restricted file.");
        }
        finally
        {
            File.SetUnixFileMode(profilePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    /// <summary>
    ///     Verifies the saved profile on Unix carries only the read and write bits of the owning user.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Write_SavedFileIsUserOnlyOnUnix()
    {
        if (OperatingSystem.IsWindows())
        {
            throw SkipException.ForSkip("Windows relies on per-user local application-data permissions.");
        }

        using var directory = new TemporaryDirectory();
        var store = CreateStore(directory.DirectoryPath);

        var write = await store.WriteAsync(
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider),
            TestContext.Current.CancellationToken);

        Assert.True(write.IsSuccess);
        Assert.Equal(
            UnixFileMode.UserRead | UnixFileMode.UserWrite,
            File.GetUnixFileMode(ProviderProfileFixtures.ProfilePath(directory.DirectoryPath)));
    }

    /// <summary>
    ///     Verifies a failed replacement keeps the previous profile intact and leaves no temporary file.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Write_FailureAfterStagingKeepsThePreviousProfile()
    {
        using var directory = new TemporaryDirectory();
        var original = ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.AnthropicProvider);
        var replacement = ProviderProfileFixtures.CreateLocalProfile();
        var store = CreateStore(directory.DirectoryPath);
        Assert.True((await store.WriteAsync(original, TestContext.Current.CancellationToken)).IsSuccess);
        var failingStore = new FileProviderProfileStore(
            directory.DirectoryPath,
            NullLogger<FileProviderProfileStore>.Instance,
            static (_, _) => throw new IOException("The injected replacement failed."));

        var write = await failingStore.WriteAsync(replacement, TestContext.Current.CancellationToken);
        var read = await store.ReadAsync(TestContext.Current.CancellationToken);

        AssertFailure(write, ErrorType.ExternalDependencyFailure, ProviderSettingsErrorCode.StorageFailure);
        Assert.True(read.IsSuccess);
        Assert.Equal(original, read.Data);
        Assert.Equal([ProviderProfileFixtures.ProfilePath(directory.DirectoryPath)], Directory.GetFiles(directory.DirectoryPath));
    }

    /// <summary>
    ///     Verifies profiles that exceed the size bound are rejected before any file is written.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Write_ProfileAboveSizeBoundIsRejectedBeforeWriting()
    {
        using var directory = new TemporaryDirectory();
        var oversized = new ProviderProfile(
            ProviderSettingsConstants.CurrentVersion,
            new string('\u4e00', ProviderSettingsConstants.MaximumRevisionLength),
            ProviderSettingsConstants.OpenAiProvider,
            ProviderSettingsConstants.ApiKeyConnection,
            new string('\u4e00', ProviderSettingsConstants.MaximumModelLength),
            200_000,
            8_192,
            ApiKey: new string('\u4e00', ProviderSettingsConstants.MaximumApiKeyLength));
        Assert.True(ProviderProfileJson.Serialize(oversized).Length > ProviderSettingsConstants.MaximumProfileBytes);

        var write = await CreateStore(directory.DirectoryPath)
            .WriteAsync(oversized, TestContext.Current.CancellationToken);

        AssertFailure(write, ErrorType.Validation, ProviderSettingsErrorCode.ProfileTooLarge);
        Assert.Empty(Directory.GetFiles(directory.DirectoryPath));
    }

    /// <summary>
    ///     Verifies an invalid profile is rejected and the folder stays empty.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Write_InvalidProfileIsRejectedWithoutWriting()
    {
        using var directory = new TemporaryDirectory();
        var invalid = ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider) with
        {
            ApiKey = null,
        };

        var write = await CreateStore(directory.DirectoryPath).WriteAsync(invalid, TestContext.Current.CancellationToken);

        AssertFailure(write, ErrorType.Validation, ProviderSettingsErrorCode.InvalidProfile);
        Assert.Empty(Directory.GetFiles(directory.DirectoryPath));
    }

    /// <summary>
    ///     Verifies removing deletes only the profile, succeeds when it is already absent, and leaves other files intact.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Remove_DeletesOnlyTheProfileAndSucceedsWhenAbsent()
    {
        using var directory = new TemporaryDirectory();
        var stateDirectory = Path.Combine(directory.DirectoryPath, "nested", "state");
        var secretsPath = Path.Combine(stateDirectory, "secrets.env");
        Directory.CreateDirectory(stateDirectory);
        await File.WriteAllTextAsync(secretsPath, "CHANGELENS_API_KEY=sk-existing\n", TestContext.Current.CancellationToken);
        var store = CreateStore(stateDirectory);

        var write = await store.WriteAsync(
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider),
            TestContext.Current.CancellationToken);
        var remove = await store.RemoveAsync(TestContext.Current.CancellationToken);
        var secondRemove = await store.RemoveAsync(TestContext.Current.CancellationToken);

        Assert.True(write.IsSuccess);
        Assert.True(remove.IsSuccess);
        Assert.True(secondRemove.IsSuccess);
        Assert.False(File.Exists(ProviderProfileFixtures.ProfilePath(stateDirectory)));
        Assert.Equal("CHANGELENS_API_KEY=sk-existing\n", await File.ReadAllTextAsync(secretsPath, TestContext.Current.CancellationToken));
        Assert.Equal([secretsPath], Directory.GetFiles(stateDirectory));
    }

    /// <summary>
    ///     Verifies no log entry, error message, or profile text contains the API key sentinel.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task Store_NeverExposesTheApiKey()
    {
        using var directory = new TemporaryDirectory();
        var logger = new RecordingLogger<FileProviderProfileStore>();
        var store = new FileProviderProfileStore(directory.DirectoryPath, logger);
        var profile = ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider);
        var write = await store.WriteAsync(profile, TestContext.Current.CancellationToken);
        var read = await store.ReadAsync(TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(
            ProviderProfileFixtures.ProfilePath(directory.DirectoryPath),
            ProviderProfileFixtures.VersionTwoDocument,
            TestContext.Current.CancellationToken);
        var unreadable = await store.ReadAsync(TestContext.Current.CancellationToken);
        var invalidWrite = await store.WriteAsync(profile with { ApiKey = null }, TestContext.Current.CancellationToken);
        var messages = new List<string> { profile.ToString(), read.Data!.ToString() };
        messages.AddRange(write.Errors.Select(error => error.Message));
        messages.AddRange(read.Errors.Select(error => error.Message));
        messages.AddRange(unreadable.Errors.Select(error => error.Message));
        messages.AddRange(invalidWrite.Errors.Select(error => error.Message));
        messages.AddRange(logger.Entries.Select(entry => entry.Message));
        messages.AddRange(logger.Entries.Where(entry => entry.Exception is not null).Select(entry => entry.Exception!.ToString()));

        Assert.NotEmpty(logger.Entries);
        Assert.DoesNotContain(messages, message => message.Contains(ProviderProfileFixtures.SentinelApiKey, StringComparison.Ordinal));
    }

    private static FileProviderProfileStore CreateStore(string directoryPath) =>
        new(directoryPath, NullLogger<FileProviderProfileStore>.Instance);

    private static async Task<Result<ProviderProfile?>> ReadDocumentAsync(string document)
    {
        using var directory = new TemporaryDirectory();
        await File.WriteAllTextAsync(
            ProviderProfileFixtures.ProfilePath(directory.DirectoryPath),
            document,
            TestContext.Current.CancellationToken);
        return await CreateStore(directory.DirectoryPath).ReadAsync(TestContext.Current.CancellationToken);
    }

    private static void AssertFailure(Result result, ErrorType expectedType, string expectedCode)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(expectedType, error.Type);
        Assert.Equal(expectedCode, error.Code);
        Assert.DoesNotContain(ProviderProfileFixtures.SentinelApiKey, error.Message, StringComparison.Ordinal);
    }
}
