using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ChangeLens.Core.ModelCompletion.Constants;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.IntegrationTests.ProviderSettings.Support;
using ChangeLens.Engine.ProviderSettings.Models;
using ChangeLens.Infrastructure.ModelCompletion.Services;
using ChangeLens.Infrastructure.ProviderSettings.Constants;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ModelCompletionModel = ChangeLens.Core.ModelCompletion.Models.ModelCompletion;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings;

/// <summary>
///     Verifies the provider settings service reads, lists, probes, saves, and removes one profile without exposing its key.
/// </summary>
public sealed class ProviderSettingsServiceTests
{
    private const string SentinelKey = "sk-test-SENTINEL-0007";
    private const string EchoedSentinel = "sk-fixture-ECHO-SENTINEL-0042";
    private const string HostedRevision = "rev-deepseek-0123456789";
    private const string ProposedRevision = "rev-deepseek-9876543210";
    private const string LocalRevision = "rev-local-0123456789";

    /// <summary>Verifies a host without a profile reports the absent state.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetAsync_ReturnsAbsentState_WhenNoProfileIsStored()
    {
        await using var host = ProviderSettingsTestHost.Create();

        var result = await host.UseAsync((service, _) => service.GetAsync(TestContext.Current.CancellationToken));

        Assert.True(result.IsSuccess);
        Assert.Equal("absent", result.Data!.State);
        Assert.Null(result.Data.Profile);
        Assert.Null(result.Data.RecoveryRevision);
    }

    /// <summary>Verifies a stored profile maps to a key-free summary with its fixed destination.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetAsync_ReturnsConfiguredSummaryWithoutTheKey()
    {
        await using var host = ProviderSettingsTestHost.Create();
        var profile = HostedProfile(HostedRevision, SentinelKey);
        await host.UseAsync(async (_, store) =>
        {
            var write = await store.WriteAsync(profile, TestContext.Current.CancellationToken);
            Assert.True(write.IsSuccess);
            return true;
        });

        var result = await host.UseAsync((service, _) => service.GetAsync(TestContext.Current.CancellationToken));

        Assert.True(result.IsSuccess);
        Assert.Equal("configured", result.Data!.State);
        var summary = Assert.IsType<ProviderProfileSummary>(result.Data.Profile);
        Assert.Equal(HostedRevision, summary.Revision);
        Assert.Equal(ProviderSettingsConstants.DeepSeekProvider, summary.Provider);
        Assert.Equal(ProviderSettingsConstants.ApiKeyConnection, summary.Connection);
        Assert.Equal("deepseek-chat", summary.Model);
        Assert.Equal(170_000, summary.ContextWindowTokens);
        Assert.Equal(8_192, summary.MaxOutputTokens);
        Assert.Equal(100_000, summary.InputLimitTokens);
        Assert.Null(summary.Port);
        Assert.True(summary.KeySaved);
        Assert.Equal("https://api.deepseek.com/v1", summary.Destination);
        var serialized = JsonSerializer.Serialize(result.Data, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotContain(SentinelKey, serialized, StringComparison.Ordinal);
    }

    /// <summary>Verifies an unreadable file reports its recovery revision, which remove accepts.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetAsync_ReturnsRecoveryRevisionForUnreadableFile_AndRemoveAcceptsIt()
    {
        await using var host = ProviderSettingsTestHost.Create();
        var bytes = Encoding.UTF8.GetBytes("{not a provider profile");
        var profilePath = Path.Combine(host.LocalStateDirectory, ProviderSettingsStoreConstants.ProfileFileName);
        await File.WriteAllBytesAsync(profilePath, bytes, TestContext.Current.CancellationToken);
        var expectedRevision = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        var get = await host.UseAsync((service, _) => service.GetAsync(TestContext.Current.CancellationToken));
        var wrongRemove = await host.UseAsync((service, _) =>
            service.RemoveAsync("0" + expectedRevision[1..], TestContext.Current.CancellationToken));
        var remove = await host.UseAsync((service, _) =>
            service.RemoveAsync(expectedRevision, TestContext.Current.CancellationToken));
        var afterRemove = await host.UseAsync((service, _) => service.GetAsync(TestContext.Current.CancellationToken));

        Assert.True(get.IsSuccess);
        Assert.Equal("unreadable", get.Data!.State);
        Assert.Equal(expectedRevision, get.Data.RecoveryRevision);
        Assert.True(wrongRemove.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.StaleRevision, wrongRemove.Errors[0].Code);
        Assert.True(remove.IsSuccess);
        Assert.Equal("removed", remove.Data!.State);
        Assert.Equal("absent", afterRemove.Data!.State);
    }

    /// <summary>Verifies models come only from the bundled catalog and local entry stays manual.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ListModels_ReturnsBundledModelsAndManualEntryRules()
    {
        await using var host = ProviderSettingsTestHost.Create();

        var hosted = await host.UseAsync((service, _) =>
            Task.FromResult(service.ListModels(ProviderSettingsConstants.DeepSeekProvider)));
        var local = await host.UseAsync((service, _) =>
            Task.FromResult(service.ListModels(ProviderSettingsConstants.LocalProvider)));
        var unsupported = await host.UseAsync((service, _) =>
            Task.FromResult(service.ListModels("unsupported")));

        Assert.True(hosted.IsSuccess);
        Assert.NotEmpty(hosted.Data!.Models);
        Assert.Contains(hosted.Data.Models, model => model.Id == "deepseek-v4-flash");
        Assert.True(hosted.Data.ManualEntryAllowed);
        Assert.True(local.IsSuccess);
        Assert.Empty(local.Data!.Models);
        Assert.True(local.Data.ManualEntryAllowed);
        Assert.True(unsupported.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.InvalidProvider, unsupported.Errors[0].Code);
    }

    /// <summary>Verifies a successful local probe stores the proposed revision and sends the exact test prompt.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveAsync_LocalProbeSuccess_StoresProposedRevision()
    {
        await using var server = LoopbackProbeServer.Start(
            """{"model":"qwen2.5-coder","choices":[{"message":{"content":"{\"ok\":true}"},"finish_reason":"stop"}]}""");
        await using var host = ProviderSettingsTestHost.Create(useRealProbe: true);
        var request = LocalRequest(server.Port, LocalRevision, expectedRevision: null);

        var result = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(request, TestContext.Current.CancellationToken));
        var stored = await host.UseAsync(async (_, store) =>
            (await store.ReadAsync(TestContext.Current.CancellationToken)).Data);

        Assert.True(result.IsSuccess);
        Assert.Equal("saved", result.Data!.State);
        Assert.Equal(LocalRevision, result.Data.Profile.Revision);
        Assert.Equal("local", result.Data.Profile.Provider);
        Assert.False(result.Data.Profile.KeySaved);
        Assert.Equal($"http://127.0.0.1:{server.Port}/v1", result.Data.Profile.Destination);
        Assert.NotNull(stored);
        Assert.Equal(LocalRevision, stored!.Revision);
        Assert.Null(stored.ApiKey);
        var probe = Assert.Single(server.RequestBodies);
        Assert.Contains("Reply with exactly this JSON object and nothing else", probe, StringComparison.Ordinal);
        Assert.Contains("Connection test.", probe, StringComparison.Ordinal);
        Assert.Contains("\"max_tokens\":512", probe, StringComparison.Ordinal);
        var headers = Assert.Single(server.RequestHeaders);
        Assert.False(headers.ContainsKey("Authorization"));
    }

    /// <summary>Verifies every probe failure maps to its stable test code and leaves the previous profile unchanged.</summary>
    /// <param name="completionCode">The completion failure code returned by the probe.</param>
    /// <param name="expectedCode">The expected provider settings test code.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(ModelCompletionErrorCode.Unauthorized, ProviderSettingsErrorCode.TestBadCredentials)]
    [InlineData(ModelCompletionErrorCode.ModelUnavailable, ProviderSettingsErrorCode.TestModelUnavailable)]
    [InlineData(ModelCompletionErrorCode.RateLimited, ProviderSettingsErrorCode.TestRateLimited)]
    [InlineData(ModelCompletionErrorCode.Timeout, ProviderSettingsErrorCode.TestTimedOut)]
    [InlineData(ModelCompletionErrorCode.ProviderUnavailable, ProviderSettingsErrorCode.TestUnreachable)]
    [InlineData(ModelCompletionErrorCode.MalformedResponse, ProviderSettingsErrorCode.TestInvalidResponse)]
    [InlineData(ModelCompletionErrorCode.EmptyReply, ProviderSettingsErrorCode.TestInvalidResponse)]
    [InlineData(ModelCompletionErrorCode.Refused, ProviderSettingsErrorCode.TestInvalidResponse)]
    [InlineData(ModelCompletionErrorCode.InputTooLarge, ProviderSettingsErrorCode.TestInvalidResponse)]
    [InlineData(ModelCompletionErrorCode.RequestFailed, ProviderSettingsErrorCode.TestInvalidResponse)]
    [InlineData("modelCompletion.unclassified", ProviderSettingsErrorCode.TestRequestFailed)]
    public async Task TestAndSaveAsync_ProbeFailureMapsToStableCodeAndKeepsThePreviousProfile(
        string completionCode,
        string expectedCode)
    {
        var previous = HostedProfile(HostedRevision, SentinelKey);
        await using var host = ProviderSettingsTestHost.Create(
            probe: _ => Result.Fail<ModelCompletionModel>(
                OperationError.ExternalDependencyFailure("The provider failed safely.", completionCode)));
        await host.UseAsync(async (_, store) =>
        {
            var write = await store.WriteAsync(previous, TestContext.Current.CancellationToken);
            Assert.True(write.IsSuccess);
            return true;
        });
        var request = HostedRequest(HostedRevision, ProposedRevision, "replace", "sk-test-replacement-0007");

        var result = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(request, TestContext.Current.CancellationToken));
        var stored = await host.UseAsync(async (_, store) =>
            (await store.ReadAsync(TestContext.Current.CancellationToken)).Data);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedCode, result.Errors[0].Code);
        Assert.Equal(previous, stored);
    }

    /// <summary>
    ///     Verifies a real local probe receives an error status and body, maps the stable test code, and exposes neither the
    ///     provider body nor its echoed sentinel in the error or engine logs.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveAsync_LocalProbeHttpErrorMapsToStableCodeAndKeepsProviderTextOutOfLogs()
    {
        var errorBody = JsonSerializer.Serialize(new
        {
            error = new
            {
                message = $"upstream rejected {EchoedSentinel}",
                type = "invalid_request_error",
                code = "invalid_api_key",
            },
        });
        await using var server = LoopbackProbeServer.Start(errorBody, HttpStatusCode.Unauthorized);
        var previous = LocalProfile(11434, LocalRevision);
        await using var host = ProviderSettingsTestHost.Create(useRealProbe: true);
        await host.UseAsync(async (_, store) =>
        {
            var write = await store.WriteAsync(previous, TestContext.Current.CancellationToken);
            Assert.True(write.IsSuccess);
            return true;
        });

        var result = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                LocalRequest(server.Port, "rev-local-9876543210", expectedRevision: LocalRevision),
                TestContext.Current.CancellationToken));
        var stored = await host.UseAsync(async (_, store) =>
            (await store.ReadAsync(TestContext.Current.CancellationToken)).Data);
        var log = host.ReadLogText();

        Assert.True(result.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.TestBadCredentials, result.Errors[0].Code);
        Assert.Equal(previous, stored);
        Assert.DoesNotContain(EchoedSentinel, result.Errors[0].Message, StringComparison.Ordinal);
        Assert.Contains(ProviderSettingsErrorCode.TestBadCredentials, log, StringComparison.Ordinal);
        Assert.DoesNotContain(EchoedSentinel, log, StringComparison.Ordinal);
        Assert.Single(server.RequestBodies);
    }

    /// <summary>
    ///     Verifies a hosted probe travels through the real fixed route with an injected handler and maps the provider error
    ///     without exposing the echoed sentinel in the error or engine logs.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveAsync_HostedRouteThroughInjectedHandlerMapsTheProviderErrorSafely()
    {
        var errorBody = JsonSerializer.Serialize(new
        {
            error = new
            {
                type = "rate_limit_exceeded",
                code = "rate_limit_exceeded",
                message = $"rate limited {EchoedSentinel}",
            },
        });
        using var handler = new StubHttpMessageHandler(HttpStatusCode.TooManyRequests, errorBody);
        var previous = HostedProfile(HostedRevision, SentinelKey);
        await using var host = ProviderSettingsTestHost.Create(
            useRealProbe: true,
            configureServices: services => services.AddHttpClient<OpenAiCompatibleModelCompletionClient>()
                .ConfigurePrimaryHttpMessageHandler(() => handler));
        await host.UseAsync(async (_, store) =>
        {
            var write = await store.WriteAsync(previous, TestContext.Current.CancellationToken);
            Assert.True(write.IsSuccess);
            return true;
        });

        var result = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                HostedRequest(HostedRevision, ProposedRevision, "replace", "sk-test-replacement-0007"),
                TestContext.Current.CancellationToken));
        var stored = await host.UseAsync(async (_, store) =>
            (await store.ReadAsync(TestContext.Current.CancellationToken)).Data);
        var log = host.ReadLogText();
        var request = Assert.Single(handler.Requests);

        Assert.True(result.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.TestRateLimited, result.Errors[0].Code);
        Assert.Equal(previous, stored);
        Assert.Equal("POST", request.Method);
        Assert.Equal("https://api.deepseek.com/v1/chat/completions", request.Uri.ToString());
        Assert.Equal("Bearer sk-test-replacement-0007", request.Headers["Authorization"]);
        Assert.DoesNotContain(EchoedSentinel, result.Errors[0].Message, StringComparison.Ordinal);
        Assert.Contains(ProviderSettingsErrorCode.TestRateLimited, log, StringComparison.Ordinal);
        Assert.DoesNotContain(EchoedSentinel, log, StringComparison.Ordinal);
    }

    /// <summary>Verifies an output-limit stop, a non-acknowledging reply, and extra properties are invalid responses.</summary>
    /// <param name="text">The probe reply text.</param>
    /// <param name="stoppedAtOutputLimit">Whether the provider stopped at the output limit.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("{\"ok\":true}", true)]
    [InlineData("{\"ok\":false}", false)]
    [InlineData("{\"ok\":true,\"extra\":true}", false)]
    [InlineData("not-json", false)]
    public async Task TestAndSaveAsync_RejectsUnusableProbeReplies(string text, bool stoppedAtOutputLimit)
    {
        await using var host = ProviderSettingsTestHost.Create(
            probe: _ => Result.Success(new ModelCompletionModel(
                "probe-model", text, 1, null, null, null, null, stoppedAtOutputLimit)));

        var result = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                LocalRequest(11434, LocalRevision, expectedRevision: null),
                TestContext.Current.CancellationToken));

        Assert.True(result.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.TestInvalidResponse, result.Errors[0].Code);
    }

    /// <summary>Verifies a busy run store refuses both changes before any profile is read.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveAndRemove_RefuseWhenAnyRunIsActiveOrPending()
    {
        await using var host = ProviderSettingsTestHost.Create(
            hasActiveOrPending: _ => Task.FromResult(Result.Success(true)));

        var save = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                LocalRequest(11434, LocalRevision, expectedRevision: null),
                TestContext.Current.CancellationToken));
        var remove = await host.UseAsync((service, _) =>
            service.RemoveAsync(LocalRevision, TestContext.Current.CancellationToken));

        Assert.Equal(ProviderSettingsErrorCode.Busy, save.Errors[0].Code);
        Assert.Equal(ProviderSettingsErrorCode.Busy, remove.Errors[0].Code);
    }

    /// <summary>Verifies stale and absent revisions are refused without changing the stored profile.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveAndRemove_RefuseStaleRevisions()
    {
        var previous = HostedProfile(HostedRevision, SentinelKey);
        await using var host = ProviderSettingsTestHost.Create();
        await host.UseAsync(async (_, store) =>
        {
            var write = await store.WriteAsync(previous, TestContext.Current.CancellationToken);
            Assert.True(write.IsSuccess);
            return true;
        });

        var save = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                HostedRequest("rev-stale-0123456789", ProposedRevision, "replace", "sk-test-replacement-0007"),
                TestContext.Current.CancellationToken));
        var remove = await host.UseAsync((service, _) =>
            service.RemoveAsync("rev-stale-0123456789", TestContext.Current.CancellationToken));
        var removeAbsent = await host.UseAsync((service, _) =>
            service.RemoveAsync(null, TestContext.Current.CancellationToken));
        var stored = await host.UseAsync(async (_, store) =>
            (await store.ReadAsync(TestContext.Current.CancellationToken)).Data);

        Assert.Equal(ProviderSettingsErrorCode.StaleRevision, save.Errors[0].Code);
        Assert.Equal(ProviderSettingsErrorCode.StaleRevision, remove.Errors[0].Code);
        Assert.Equal(ProviderSettingsErrorCode.StaleRevision, removeAbsent.Errors[0].Code);
        Assert.Equal(previous, stored);
    }

    /// <summary>Verifies reuse is refused across a different provider and invalid limits name their field.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveAsync_RefusesReuseAcrossProviderAndInvalidLimits()
    {
        var previous = HostedProfile(HostedRevision, SentinelKey);
        await using var host = ProviderSettingsTestHost.Create();
        await host.UseAsync(async (_, store) =>
        {
            var write = await store.WriteAsync(previous, TestContext.Current.CancellationToken);
            Assert.True(write.IsSuccess);
            return true;
        });

        var reuseAcrossProvider = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                new ProviderSettingsTestAndSaveParameters
                {
                    ExpectedRevision = HostedRevision,
                    ProposedRevision = ProposedRevision,
                    Provider = ProviderSettingsConstants.OpenAiProvider,
                    Connection = ProviderSettingsConstants.ApiKeyConnection,
                    Model = "gpt-4o",
                    ContextWindowTokens = 170_000,
                    MaxOutputTokens = 8_192,
                    Key = new ProviderSettingsKeyParameters { Mode = "reuse" },
                },
                TestContext.Current.CancellationToken));
        var invalidLimits = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                LocalRequest(11434, LocalRevision, expectedRevision: HostedRevision, contextWindowTokens: 1_000),
                TestContext.Current.CancellationToken));

        Assert.Equal(ProviderSettingsErrorCode.InvalidProfile, reuseAcrossProvider.Errors[0].Code);
        Assert.Contains("provider", reuseAcrossProvider.Errors[0].Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ProviderSettingsErrorCode.InvalidProfile, invalidLimits.Errors[0].Code);
        Assert.Contains("contextWindowTokens", invalidLimits.Errors[0].Message, StringComparison.Ordinal);
    }

    /// <summary>Verifies an unreadable recovery revision can be replaced, while a wrong one is stale.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveAsync_AcceptsTheUnreadableRecoveryRevision()
    {
        await using var host = ProviderSettingsTestHost.Create();
        var bytes = Encoding.UTF8.GetBytes("not a profile");
        var profilePath = Path.Combine(host.LocalStateDirectory, ProviderSettingsStoreConstants.ProfileFileName);
        await File.WriteAllBytesAsync(profilePath, bytes, TestContext.Current.CancellationToken);
        var recoveryRevision = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var wrong = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                LocalRequest(11434, LocalRevision, expectedRevision: "0" + recoveryRevision[1..]),
                TestContext.Current.CancellationToken));

        var replaced = await host.UseAsync((service, _) =>
            service.TestAndSaveAsync(
                LocalRequest(11434, LocalRevision, expectedRevision: recoveryRevision),
                TestContext.Current.CancellationToken));
        var stored = await host.UseAsync(async (_, store) =>
            (await store.ReadAsync(TestContext.Current.CancellationToken)).Data);

        Assert.Equal(ProviderSettingsErrorCode.StaleRevision, wrong.Errors[0].Code);
        Assert.True(replaced.IsSuccess);
        Assert.Equal(LocalRevision, stored!.Revision);
    }

    /// <summary>Verifies a configured profile is removed only with its exact revision.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task RemoveAsync_RemovesOnlyTheMatchingConfiguredRevision()
    {
        var profile = LocalProfile(11434, LocalRevision);
        await using var host = ProviderSettingsTestHost.Create();
        await host.UseAsync(async (_, store) =>
        {
            var write = await store.WriteAsync(profile, TestContext.Current.CancellationToken);
            Assert.True(write.IsSuccess);
            return true;
        });

        var remove = await host.UseAsync((service, _) =>
            service.RemoveAsync(LocalRevision, TestContext.Current.CancellationToken));
        var get = await host.UseAsync((service, _) => service.GetAsync(TestContext.Current.CancellationToken));

        Assert.True(remove.IsSuccess);
        Assert.Equal("removed", remove.Data!.State);
        Assert.Equal("absent", get.Data!.State);
    }

    private static ProviderProfile HostedProfile(string revision, string apiKey) => new(
        ProviderSettingsConstants.CurrentVersion,
        revision,
        ProviderSettingsConstants.DeepSeekProvider,
        ProviderSettingsConstants.ApiKeyConnection,
        "deepseek-chat",
        170_000,
        8_192,
        100_000,
        ApiKey: apiKey);

    private static ProviderProfile LocalProfile(int port, string revision) => new(
        ProviderSettingsConstants.CurrentVersion,
        revision,
        ProviderSettingsConstants.LocalProvider,
        ProviderSettingsConstants.LocalConnection,
        "qwen2.5-coder",
        170_000,
        8_192,
        Port: port);

    private static ProviderSettingsTestAndSaveParameters LocalRequest(
        int port,
        string proposedRevision,
        string? expectedRevision,
        int contextWindowTokens = 170_000) => new()
    {
        ExpectedRevision = expectedRevision,
        ProposedRevision = proposedRevision,
        Provider = ProviderSettingsConstants.LocalProvider,
        Connection = ProviderSettingsConstants.LocalConnection,
        Model = "qwen2.5-coder",
        ContextWindowTokens = contextWindowTokens,
        MaxOutputTokens = 8_192,
        Port = port,
    };

    private static ProviderSettingsTestAndSaveParameters HostedRequest(
        string expectedRevision,
        string proposedRevision,
        string mode,
        string apiKey) => new()
    {
        ExpectedRevision = expectedRevision,
        ProposedRevision = proposedRevision,
        Provider = ProviderSettingsConstants.DeepSeekProvider,
        Connection = ProviderSettingsConstants.ApiKeyConnection,
        Model = "deepseek-chat",
        ContextWindowTokens = 170_000,
        MaxOutputTokens = 8_192,
        InputLimitTokens = 100_000,
        Key = new ProviderSettingsKeyParameters { Mode = mode, ApiKey = apiKey },
    };
}
