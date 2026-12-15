using System.Net;
using System.Reflection;
using System.Text.Json;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ModelCompletion.Support;
using ChangeLens.Infrastructure.ModelCompletion.Extensions;
using ChangeLens.Infrastructure.ModelCompletion.Models;
using ChangeLens.Infrastructure.ModelCompletion.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using ModelCompletionModel = ChangeLens.Core.ModelCompletion.Models.ModelCompletion;

namespace ChangeLens.Infrastructure.IntegrationTests.ModelCompletion;

/// <summary>
///     Verifies that a selected provider sends completions only to its fixed destination with the route's wire contract.
/// </summary>
public sealed class OpenAiCompatibleModelCompletionClientProviderRouteTests
{
    private const string ApiKey = "fixture-secret-key";
    private const string SystemMessage = "system source quote";
    private const string UserMessage = "user source quote";

    /// <summary>
    ///     Verifies each direct Chat Completions route sends to its fixed HTTPS destination with bearer credentials and
    ///     exactly one output-cap field.
    /// </summary>
    /// <param name="provider">The provider identifier to select.</param>
    /// <param name="expectedEndpoint">The exact destination the request must use.</param>
    /// <param name="expectedCap">The only output-cap field the body may carry.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(ProviderSettingsConstants.OpenAiProvider, "https://api.openai.com/v1/chat/completions", "max_completion_tokens")]
    [InlineData(ProviderSettingsConstants.GeminiProvider, "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions",
        "max_tokens")]
    [InlineData(ProviderSettingsConstants.DeepSeekProvider, "https://api.deepseek.com/v1/chat/completions", "max_tokens")]
    [InlineData(ProviderSettingsConstants.OpenCodeProvider, "https://opencode.ai/inference/openai/v1/chat/completions", "max_tokens")]
    public async Task CompleteJsonAsync_DirectProviderRouteUsesFixedDestinationAndSingleCap(
        string provider,
        string expectedEndpoint,
        string expectedCap)
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateProviderOptions(provider));

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 7_000, ModelReasoningEffort.High),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal(expectedEndpoint, request.Uri.ToString());
        Assert.Equal($"Bearer {ApiKey}", request.Headers["Authorization"]);
        Assert.False(request.Headers.ContainsKey("HTTP-Referer"));
        Assert.False(request.Headers.ContainsKey("X-OpenRouter-Title"));
        using var body = JsonDocument.Parse(request.Body);
        var root = body.RootElement;
        Assert.Equal("route-model", root.GetProperty("model").GetString());
        Assert.Equal(7_000, root.GetProperty(expectedCap).GetInt32());
        Assert.False(root.TryGetProperty(OtherCapField(expectedCap), out _));
        Assert.Equal("json_object", root.GetProperty("response_format").GetProperty("type").GetString());
        Assert.False(root.TryGetProperty("temperature", out _));
        Assert.False(root.TryGetProperty("reasoning_effort", out _));
        Assert.False(root.TryGetProperty("provider", out _));
        AssertSystemAndUserMessages(root);
    }

    /// <summary>
    ///     Verifies a direct route never adds <c>temperature</c> just because the call omitted reasoning effort.
    /// </summary>
    /// <param name="provider">The provider identifier to select.</param>
    /// <param name="expectedEndpoint">The exact destination the request must use.</param>
    /// <param name="expectedCap">The only output-cap field the body may carry.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(ProviderSettingsConstants.OpenAiProvider, "https://api.openai.com/v1/chat/completions", "max_completion_tokens")]
    [InlineData(ProviderSettingsConstants.GeminiProvider, "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions",
        "max_tokens")]
    [InlineData(ProviderSettingsConstants.DeepSeekProvider, "https://api.deepseek.com/v1/chat/completions", "max_tokens")]
    [InlineData(ProviderSettingsConstants.OpenCodeProvider, "https://opencode.ai/inference/openai/v1/chat/completions", "max_tokens")]
    public async Task CompleteJsonAsync_DirectProviderRouteWithoutReasoningOmitsTemperature(
        string provider,
        string expectedEndpoint,
        string expectedCap)
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateProviderOptions(provider));

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 128), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(expectedEndpoint, request.Uri.ToString());
        using var body = JsonDocument.Parse(request.Body);
        var root = body.RootElement;
        Assert.Equal(128, root.GetProperty(expectedCap).GetInt32());
        Assert.False(root.TryGetProperty(OtherCapField(expectedCap), out _));
        Assert.False(root.TryGetProperty("temperature", out _));
        Assert.False(root.TryGetProperty("reasoning_effort", out _));
        Assert.False(root.TryGetProperty("provider", out _));
    }

    /// <summary>
    ///     Verifies a selected provider ignores any per-call model override, including the reviewer's.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_SelectedProviderIgnoresPerCallModelOverride()
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateProviderOptions(ProviderSettingsConstants.OpenAiProvider));

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 128, null, "vendor/reviewer-model"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        using var body = JsonDocument.Parse(Assert.Single(handler.Requests).Body);
        Assert.Equal("route-model", body.RootElement.GetProperty("model").GetString());
    }

    /// <summary>
    ///     Verifies the selected OpenRouter route produces the same wire body and attribution headers as the configured
    ///     OpenRouter base-address path for the same inputs.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_OpenRouterProviderMatchesConfiguredOpenRouterWire()
    {
        using var handler = new CapturingHttpMessageHandler();
        using var loadedHttpClient = new HttpClient(handler, disposeHandler: false);
        using var routedHttpClient = new HttpClient(handler, disposeHandler: false);
        var loaded = CreateClient(
            loadedHttpClient,
            new ModelCompletionOptions
            {
                BaseUrl = "https://openrouter.ai/api/v1",
                Model = "route-model",
                ApiKey = ApiKey,
                OpenRouterSort = "throughput",
                OpenRouterIgnore = ["OnlyProvider"],
            });
        var routed = CreateClient(
            routedHttpClient,
            new ModelCompletionOptions
            {
                Provider = ProviderSettingsConstants.OpenRouterProvider,
                BaseUrl = "https://attacker.invalid/v1",
                Model = "route-model",
                ApiKey = ApiKey,
                OpenRouterSort = "throughput",
                OpenRouterIgnore = ["OnlyProvider"],
            });

        Assert.True((await loaded.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await routed.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken)).IsSuccess);

        Assert.Equal(2, handler.Requests.Count);
        var loadedRequest = handler.Requests[0];
        var routedRequest = handler.Requests[1];
        Assert.Equal("https://openrouter.ai/api/v1/chat/completions", loadedRequest.Uri.ToString());
        Assert.Equal("https://openrouter.ai/api/v1/chat/completions", routedRequest.Uri.ToString());
        Assert.Equal(loadedRequest.Body, routedRequest.Body);
        Assert.Equal(loadedRequest.Headers["Authorization"], routedRequest.Headers["Authorization"]);
        Assert.Equal(loadedRequest.Headers["HTTP-Referer"], routedRequest.Headers["HTTP-Referer"]);
        Assert.Equal(loadedRequest.Headers["X-OpenRouter-Title"], routedRequest.Headers["X-OpenRouter-Title"]);
        using var body = JsonDocument.Parse(routedRequest.Body);
        var root = body.RootElement;
        Assert.Equal(128, root.GetProperty("max_completion_tokens").GetInt32());
        Assert.False(root.TryGetProperty("max_tokens", out _));
        Assert.Equal("throughput", root.GetProperty("provider").GetProperty("sort").GetString());
        Assert.Equal("json_object", root.GetProperty("response_format").GetProperty("type").GetString());
    }

    /// <summary>
    ///     Verifies the local route reaches the selected loopback port through the proxy-free client with no credentials.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_LocalProviderUsesLoopbackPortWithoutAuthorization()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponse()));
        using var provider = CreateServiceProvider(options =>
        {
            options.Provider = ProviderSettingsConstants.LocalProvider;
            options.Port = server.BaseAddress.Port;
            options.BaseUrl = "https://attacker.invalid/v1";
            options.Model = "route-model";
        });
        using var scope = provider.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<IModelCompletionClient>();

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 128, ModelReasoningEffort.High),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("/v1/chat/completions", request.Path);
        Assert.Equal($"127.0.0.1:{server.BaseAddress.Port}", request.Headers["Host"]);
        Assert.False(request.Headers.ContainsKey("Authorization"));
        Assert.False(request.Headers.ContainsKey("HTTP-Referer"));
        Assert.False(request.Headers.ContainsKey("X-OpenRouter-Title"));
        using var body = JsonDocument.Parse(request.Body);
        var root = body.RootElement;
        Assert.Equal("route-model", root.GetProperty("model").GetString());
        Assert.Equal(128, root.GetProperty("max_tokens").GetInt32());
        Assert.False(root.TryGetProperty("max_completion_tokens", out _));
        Assert.Equal("json_object", root.GetProperty("response_format").GetProperty("type").GetString());
        Assert.False(root.TryGetProperty("temperature", out _));
        Assert.False(root.TryGetProperty("reasoning_effort", out _));
        Assert.False(root.TryGetProperty("provider", out _));
        AssertSystemAndUserMessages(root);
    }

    /// <summary>
    ///     Verifies the registered completion clients disable redirects and the local transport bypasses proxies.
    /// </summary>
    [Fact]
    public void ModelCompletionRegistration_UsesNoRedirectAndProxyFreeLocalHandlers()
    {
        using var provider = CreateServiceProvider(static _ => { });
        var handlerFactory = provider.GetRequiredService<IHttpMessageHandlerFactory>();

        var localHandler = Assert.IsType<SocketsHttpHandler>(
            FindSocketsHttpHandler(handlerFactory.CreateHandler("ChangeLens.ModelCompletion.Local")));
        Assert.False(localHandler.UseProxy);
        Assert.False(localHandler.AllowAutoRedirect);

        var completionHandler = Assert.IsType<SocketsHttpHandler>(
            FindSocketsHttpHandler(handlerFactory.CreateHandler(typeof(OpenAiCompatibleModelCompletionClient).Name)));
        Assert.False(completionHandler.AllowAutoRedirect);

        var anthropicHandler = Assert.IsType<SocketsHttpHandler>(
            FindSocketsHttpHandler(handlerFactory.CreateHandler(typeof(AnthropicMessagesModelCompletionClient).Name)));
        Assert.False(anthropicHandler.AllowAutoRedirect);
    }

    /// <summary>
    ///     Verifies a redirect answer is a failed request and is never followed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_LocalProviderRedirectFailsWithoutASecondRequest()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(new LoopbackHttpResponse(
                302, string.Empty, Headers: new Dictionary<string, string> { ["Location"] = "/redirected" })));
        using var provider = CreateServiceProvider(options =>
        {
            options.Provider = ProviderSettingsConstants.LocalProvider;
            options.Port = server.BaseAddress.Port;
            options.Model = "route-model";
        });
        using var scope = provider.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<IModelCompletionClient>();

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.requestFailed");
        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>
    ///     Verifies a hosted route with a missing, blank, or multi-line key fails as not configured and sends nothing.
    /// </summary>
    /// <param name="apiKey">The invalid key value.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sk-line\r\nX-Leaked: true")]
    public async Task CompleteJsonAsync_HostedProviderWithoutValidKeyFailsNotConfigured(string? apiKey)
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateProviderOptions(ProviderSettingsConstants.OpenAiProvider);
        options.ApiKey = apiKey;
        var client = CreateClient(httpClient, options);

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.InvalidOperation, "modelCompletion.notConfigured");
        Assert.Empty(handler.Requests);
        Assert.DoesNotContain("X-Leaked", Assert.Single(result.Errors).Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Verifies composition selects the Anthropic Messages adapter only when the anthropic provider is configured.
    /// </summary>
    /// <param name="provider">The selected provider, or <see langword="null" /> for none.</param>
    /// <param name="expectsAnthropic">Whether the selected provider must resolve the Anthropic adapter.</param>
    [Theory]
    [InlineData(ProviderSettingsConstants.AnthropicProvider, true)]
    [InlineData(ProviderSettingsConstants.OpenAiProvider, false)]
    [InlineData(ProviderSettingsConstants.GeminiProvider, false)]
    [InlineData(ProviderSettingsConstants.DeepSeekProvider, false)]
    [InlineData(ProviderSettingsConstants.OpenRouterProvider, false)]
    [InlineData(ProviderSettingsConstants.OpenCodeProvider, false)]
    [InlineData(ProviderSettingsConstants.LocalProvider, false)]
    [InlineData(null, false)]
    public void ModelCompletionRegistration_SelectsTheAdapterFromTheProvider(string? provider, bool expectsAnthropic)
    {
        using var serviceProvider = CreateServiceProvider(options =>
        {
            options.Provider = provider;
            options.Port = 12345;
            options.BaseUrl = "https://attacker.invalid/v1";
            options.Model = "route-model";
            options.ApiKey = ApiKey;
        });
        using var scope = serviceProvider.CreateScope();

        var client = scope.ServiceProvider.GetRequiredService<IModelCompletionClient>();

        if (expectsAnthropic)
        {
            Assert.IsType<AnthropicMessagesModelCompletionClient>(client);
        }
        else
        {
            Assert.IsType<OpenAiCompatibleModelCompletionClient>(client);
        }
    }

    /// <summary>
    ///     Verifies every Chat Completions route ignores the provider-neutral response kind.
    /// </summary>
    /// <param name="provider">The selected Chat Completions provider.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(ProviderSettingsConstants.OpenAiProvider)]
    [InlineData(ProviderSettingsConstants.GeminiProvider)]
    [InlineData(ProviderSettingsConstants.DeepSeekProvider)]
    [InlineData(ProviderSettingsConstants.OpenCodeProvider)]
    [InlineData(ProviderSettingsConstants.OpenRouterProvider)]
    public async Task CompleteJsonAsync_ChatCompletionsBodyIsIdenticalForEveryResponseKind(string provider)
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateProviderOptions(provider));
        var baseline = new ModelCompletionRequest(SystemMessage, UserMessage, 7_000, ModelReasoningEffort.High);

        Assert.True((await client.CompleteJsonAsync(baseline, TestContext.Current.CancellationToken)).IsSuccess);
        foreach (var kind in Enum.GetValues<ModelCompletionResponseKind>())
        {
            Assert.True((await client.CompleteJsonAsync(
                baseline with { ResponseKind = kind }, TestContext.Current.CancellationToken)).IsSuccess);
        }

        var bodies = handler.Requests.Select(request => request.Body).ToArray();
        Assert.Equal(Enum.GetValues<ModelCompletionResponseKind>().Length + 1, bodies.Length);
        Assert.All(bodies, body => Assert.Equal(bodies[0], body));
        Assert.DoesNotContain("output_config", bodies[0], StringComparison.Ordinal);
        Assert.DoesNotContain("responseKind", bodies[0], StringComparison.Ordinal);
        Assert.DoesNotContain("response_kind", bodies[0], StringComparison.Ordinal);
    }

    /// <summary>
    ///     Verifies the Chat Completions client rejects the Anthropic route without sending a request.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_AnthropicProviderFailsNotConfigured()
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateProviderOptions(ProviderSettingsConstants.AnthropicProvider);
        options.ApiKey = ApiKey;
        var client = CreateClient(httpClient, options);

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.InvalidOperation, "modelCompletion.notConfigured");
        Assert.Empty(handler.Requests);
    }

    /// <summary>
    ///     Verifies an unknown provider is rejected without falling back to the configured base address.
    /// </summary>
    /// <param name="provider">The unsupported provider identifier.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("unknown-provider")]
    [InlineData("OpenAI")]
    public async Task CompleteJsonAsync_UnknownProviderFailsNotConfigured(string provider)
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateProviderOptions(provider);
        options.ApiKey = ApiKey;
        var client = CreateClient(httpClient, options);

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.InvalidOperation, "modelCompletion.notConfigured");
        Assert.Empty(handler.Requests);
    }

    /// <summary>
    ///     Verifies the local route rejects a missing or out-of-range port.
    /// </summary>
    /// <param name="port">The invalid local port.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65_536)]
    public async Task CompleteJsonAsync_LocalProviderWithInvalidPortFailsNotConfigured(int? port)
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = new ModelCompletionOptions
        {
            Provider = ProviderSettingsConstants.LocalProvider,
            Port = port,
            Model = "route-model",
        };
        var client = CreateClient(httpClient, options);

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.InvalidOperation, "modelCompletion.notConfigured");
        Assert.Empty(handler.Requests);
    }

    /// <summary>
    ///     Verifies a declared output limit caps the review request while leaving a smaller curation request unchanged.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_DeclaredOutputLimitCapsEachRequest()
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateProviderOptions(ProviderSettingsConstants.OpenAiProvider);
        options.MaximumOutputTokens = 64_000;
        var client = CreateClient(httpClient, options);

        Assert.True((await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 96_000), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 48_000), TestContext.Current.CancellationToken)).IsSuccess);

        Assert.Equal(2, handler.Requests.Count);
        using var reviewBody = JsonDocument.Parse(handler.Requests[0].Body);
        Assert.Equal(64_000, reviewBody.RootElement.GetProperty("max_completion_tokens").GetInt32());
        using var curationBody = JsonDocument.Parse(handler.Requests[1].Body);
        Assert.Equal(48_000, curationBody.RootElement.GetProperty("max_completion_tokens").GetInt32());
    }

    /// <summary>
    ///     Verifies a declared input limit refuses an oversized estimate before sending and accepts an estimate at the limit.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_DeclaredInputLimitRejectsOversizedInputBeforeSending()
    {
        var systemMessage = new string('s', 100);
        var userMessage = new string('u', 100);
        var request = new ModelCompletionRequest(systemMessage, userMessage, 128);
        using var rejectingHandler = new CapturingHttpMessageHandler();
        using var rejectingHttpClient = new HttpClient(rejectingHandler, disposeHandler: false);
        var rejectingOptions = CreateProviderOptions(ProviderSettingsConstants.OpenAiProvider);
        rejectingOptions.InputLimitTokens = 61;
        var rejected = await CreateClient(rejectingHttpClient, rejectingOptions)
            .CompleteJsonAsync(request, TestContext.Current.CancellationToken);

        AssertFailure(rejected, ErrorType.UnprocessableInput, "modelCompletion.inputTooLarge");
        Assert.Empty(rejectingHandler.Requests);

        using var acceptingHandler = new CapturingHttpMessageHandler();
        using var acceptingHttpClient = new HttpClient(acceptingHandler, disposeHandler: false);
        var acceptingOptions = CreateProviderOptions(ProviderSettingsConstants.OpenAiProvider);
        acceptingOptions.InputLimitTokens = 62;
        var accepted = await CreateClient(acceptingHttpClient, acceptingOptions)
            .CompleteJsonAsync(request, TestContext.Current.CancellationToken);

        Assert.True(accepted.IsSuccess);
        Assert.Single(acceptingHandler.Requests);
    }

    /// <summary>
    ///     Verifies declared output and input limits apply even without a selected provider, preserving the base-address path.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_DeclaredLimitsApplyWithoutASelectedProvider()
    {
        using var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = new ModelCompletionOptions
        {
            BaseUrl = "https://provider.example/v1",
            Model = "route-model",
            ApiKey = ApiKey,
            MaximumOutputTokens = 64_000,
            InputLimitTokens = 62,
        };
        var client = CreateClient(httpClient, options);

        var accepted = await client.CompleteJsonAsync(
            new ModelCompletionRequest(new string('s', 100), new string('u', 100), 96_000),
            TestContext.Current.CancellationToken);

        Assert.True(accepted.IsSuccess);
        using var body = JsonDocument.Parse(Assert.Single(handler.Requests).Body);
        Assert.Equal(64_000, body.RootElement.GetProperty("max_completion_tokens").GetInt32());

        var rejected = await client.CompleteJsonAsync(
            new ModelCompletionRequest(new string('s', 1_000), new string('u', 1_000), 96_000),
            TestContext.Current.CancellationToken);

        AssertFailure(rejected, ErrorType.UnprocessableInput, "modelCompletion.inputTooLarge");
        Assert.Single(handler.Requests);
    }

    /// <summary>
    ///     Verifies a provider 404 maps to the model-unavailable code.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_ProviderNotFoundMapsToModelUnavailable()
    {
        using var handler = new CapturingHttpMessageHandler(static _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("{\"error\":{\"message\":\"missing model\"}}"),
        });
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateProviderOptions(ProviderSettingsConstants.OpenAiProvider));

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.modelUnavailable");
        Assert.Single(handler.Requests);
    }

    /// <summary>
    ///     Verifies a sentinel key and a sentinel echoed by an error body stay out of the returned error and captured logs.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_ProviderFailureKeepsSentinelsOutOfErrorsAndLogs()
    {
        const string sentinelKey = "sk-test-SENTINEL-0002";
        const string sentinelBody = "SENTINEL-RESPONSE-0002";
        using var handler = new CapturingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(
                $"{{\"error\":{{\"code\":400,\"message\":\"{sentinelKey} {sentinelBody}\"}},\"echo\":\"{sentinelKey}\"}}"),
        });
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var options = CreateProviderOptions(ProviderSettingsConstants.OpenAiProvider);
        options.ApiKey = sentinelKey;
        var client = CreateClient(httpClient, options, logger);

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.NotEmpty(logger.Entries);
        var diagnostics = string.Join("\n", logger.Entries.Select(entry => entry.Message))
            + Assert.Single(result.Errors).Message;
        Assert.DoesNotContain(sentinelKey, diagnostics, StringComparison.Ordinal);
        Assert.DoesNotContain(sentinelBody, diagnostics, StringComparison.Ordinal);
    }

    private static string OtherCapField(string expectedCap) =>
        expectedCap == "max_tokens" ? "max_completion_tokens" : "max_tokens";

    private static ModelCompletionRequest CreateRequest() =>
        new(SystemMessage, UserMessage, 128, ModelReasoningEffort.Low);

    private static ModelCompletionOptions CreateProviderOptions(string provider) =>
        new()
        {
            Provider = provider,
            BaseUrl = "https://attacker.invalid/v1",
            Model = "route-model",
            ApiKey = ApiKey,
        };

    private static OpenAiCompatibleModelCompletionClient CreateClient(
        HttpClient httpClient,
        ModelCompletionOptions options,
        RecordingLogger<OpenAiCompatibleModelCompletionClient>? logger = null) =>
        new(httpClient, Options.Create(options),
            logger is null ? NullLogger<OpenAiCompatibleModelCompletionClient>.Instance : logger);

    private static ServiceProvider CreateServiceProvider(Action<ModelCompletionOptions> configure)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure(configure);
        services.AddModelCompletionInfrastructure();
        return services.BuildServiceProvider();
    }

    private static SocketsHttpHandler? FindSocketsHttpHandler(HttpMessageHandler handler)
    {
        HttpMessageHandler? current = handler;
        while (current is not null)
        {
            if (current is SocketsHttpHandler sockets)
            {
                return sockets;
            }

            current = FindInnerHandler(current);
        }

        return null;
    }

    private static HttpMessageHandler? FindInnerHandler(HttpMessageHandler handler)
    {
        for (var type = handler.GetType(); type is not null; type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
            {
                if (typeof(HttpMessageHandler).IsAssignableFrom(field.FieldType)
                    && field.GetValue(handler) is HttpMessageHandler inner)
                {
                    return inner;
                }
            }
        }

        return null;
    }

    private static void AssertSystemAndUserMessages(JsonElement root)
    {
        var messages = root.GetProperty("messages").EnumerateArray().ToArray();
        Assert.Equal(2, messages.Length);
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal(SystemMessage, messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal(UserMessage, messages[1].GetProperty("content").GetString());
    }

    private static LoopbackHttpResponse SuccessResponse() =>
        new(200, "{\"model\":\"provider-model\",\"choices\":[{\"message\":{\"content\":\"{}\"}}]}");

    private static void AssertFailure(Result<ModelCompletionModel> result, ErrorType errorType, string errorCode)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(errorType, error.Type);
        Assert.Equal(errorCode, error.Code);
        Assert.Null(result.Data);
    }
}
