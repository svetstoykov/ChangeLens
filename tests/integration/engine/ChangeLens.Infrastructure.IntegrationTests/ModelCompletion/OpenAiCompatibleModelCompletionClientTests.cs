using System.Net.Sockets;
using System.Net;
using System.Text.Json;
using ChangeLens.Core.ModelCompletion.Constants;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ModelCompletion.Support;
using ChangeLens.Infrastructure.ModelCompletion.Constants;
using ChangeLens.Infrastructure.ModelCompletion.Extensions;
using ChangeLens.Infrastructure.ModelCompletion.Models;
using ChangeLens.Infrastructure.ModelCompletion.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;
using ModelCompletionModel = ChangeLens.Core.ModelCompletion.Models.ModelCompletion;

namespace ChangeLens.Infrastructure.IntegrationTests.ModelCompletion;

/// <summary>
///     Verifies the OpenAI-compatible completion adapter through real loopback HTTP sockets.
/// </summary>
public sealed class OpenAiCompatibleModelCompletionClientTests
{
    private const string ApiKey = "fixture-secret-key";
    private const string SystemMessage = "system source quote";
    private const string UserMessage = "user source quote";

    /// <summary>
    ///     Asynchronously sends the endpoint, authorization, JSON response format, and token settings expected by the provider.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_RequestContainsProviderContractWithoutTools()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponse("{\"ok\":true}")));
        using var httpClient = new HttpClient();
        var client = CreateClient(
            httpClient,
            new ModelCompletionOptions
            {
                BaseUrl = new Uri(server.BaseAddress, "v1").ToString(),
                Model = "fixture-model",
                ApiKey = ApiKey,
            });

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 321, ModelReasoningEffort.High),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("/v1/chat/completions", request.Path);
        Assert.Equal($"Bearer {ApiKey}", request.Headers["Authorization"]);
        using var body = JsonDocument.Parse(request.Body);
        var root = body.RootElement;
        Assert.Equal("fixture-model", root.GetProperty("model").GetString());
        Assert.Equal(321, root.GetProperty("max_completion_tokens").GetInt32());
        Assert.False(root.TryGetProperty("max_tokens", out _));
        Assert.False(root.TryGetProperty("temperature", out _));
        Assert.Equal("json_object", root.GetProperty("response_format").GetProperty("type").GetString());
        Assert.Equal("high", root.GetProperty("reasoning_effort").GetString());
        Assert.False(root.TryGetProperty("tools", out _));
        var messages = root.GetProperty("messages").EnumerateArray().ToArray();
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal(SystemMessage, messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal(UserMessage, messages[1].GetProperty("content").GetString());
    }

    /// <summary>
    ///     Asynchronously sends configured OpenRouter routing preferences, dropping unknown values, and omits them when none are set.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_OpenRouterRoutingIsSentOnlyWhenConfigured()
    {
        using var handler = new CapturingHttpMessageHandler();
        async Task SendAsync(string? sort, IReadOnlyList<string> ignore)
        {
            using var httpClient = new HttpClient(handler, disposeHandler: false);
            var options = new ModelCompletionOptions
            {
                BaseUrl = "https://provider.example/v1", Model = "fixture-model", ApiKey = ApiKey, OpenRouterSort = sort, OpenRouterIgnore = ignore,
            };
            await CreateClient(httpClient, options).CompleteJsonAsync(CreateRequest(), CancellationToken.None);
        }

        await SendAsync("Throughput", [" OpenInference ", ""]);
        await SendAsync("fastest", ["OpenInference"]);
        await SendAsync(null, []);

        Assert.Equal(3, handler.Requests.Count);
        using var sorted = JsonDocument.Parse(handler.Requests[0].Body);
        var provider = sorted.RootElement.GetProperty("provider");
        Assert.Equal("throughput", provider.GetProperty("sort").GetString());
        Assert.Equal(["OpenInference"], provider.GetProperty("ignore").EnumerateArray().Select(name => name.GetString()));
        using var unknownSort = JsonDocument.Parse(handler.Requests[1].Body);
        Assert.False(unknownSort.RootElement.GetProperty("provider").TryGetProperty("sort", out _));
        using var unset = JsonDocument.Parse(handler.Requests[2].Body);
        Assert.False(unset.RootElement.TryGetProperty("provider", out _));
    }

    /// <summary>
    ///     Asynchronously sends a request's own model instead of the configured one.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_RequestModelOverridesTheConfiguredModel()
    {
        await using var server = await LoopbackHttpServer.StartAsync(static (_, _) => Task.FromResult(SuccessResponse("{}")));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 128, null, "vendor/reviewer-model"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        using var body = JsonDocument.Parse(Assert.Single(server.Requests).Body);
        Assert.Equal("vendor/reviewer-model", body.RootElement.GetProperty("model").GetString());
    }

    /// <summary>
    ///     Asynchronously sends temperature 0 and omits reasoning effort when the call is not a reasoning request.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_RequestWithoutReasoningSendsTemperatureAndOmitsReasoningEffort()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponse("{\"ok\":true}")));
        using var httpClient = new HttpClient();
        var client = CreateClient(
            httpClient,
            new ModelCompletionOptions
            {
                BaseUrl = new Uri(server.BaseAddress, "v1").ToString(),
                Model = "fixture-model",
                ApiKey = ApiKey,
            });

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 321),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        using var body = JsonDocument.Parse(Assert.Single(server.Requests).Body);
        var root = body.RootElement;
        Assert.Equal(321, root.GetProperty("max_completion_tokens").GetInt32());
        Assert.Equal(0, root.GetProperty("temperature").GetDouble());
        Assert.False(root.TryGetProperty("max_tokens", out _));
        Assert.False(root.TryGetProperty("reasoning_effort", out _));
    }

    /// <summary>
    ///     Asynchronously maps the provider model, response text, latency, and every supported usage count.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_ReplyWithUsageMapsCompletionAndCounts()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponseWithUsage("{\"answer\":1}")));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var completion = Assert.IsType<ModelCompletionModel>(result.Data);
        Assert.Equal("provider-model", completion.Model);
        Assert.Equal("{\"answer\":1}", completion.Text);
        Assert.True(completion.LatencyMilliseconds >= 0);
        Assert.Equal(17, completion.InputTokens);
        Assert.Equal(8, completion.OutputTokens);
        Assert.Equal(4, completion.CachedInputTokens);
        Assert.Equal(3, completion.ReasoningTokens);
    }

    /// <summary>
    ///     Asynchronously preserves null usage measurements when the provider omits the usage block.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_ReplyWithoutUsagePreservesNullCounts()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponse("{\"answer\":1}")));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var completion = Assert.IsType<ModelCompletionModel>(result.Data);
        Assert.Null(completion.InputTokens);
        Assert.Null(completion.OutputTokens);
        Assert.Null(completion.CachedInputTokens);
        Assert.Null(completion.ReasoningTokens);
    }

    /// <summary>
    ///     Asynchronously maps provider HTTP statuses to their stable transport-independent errors.
    /// </summary>
    /// <param name="statusCode">The provider response status.</param>
    /// <param name="errorType">The expected broad error category.</param>
    /// <param name="errorCode">The expected stable error code.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(400, ErrorType.ExternalDependencyFailure, "modelCompletion.requestFailed")]
    [InlineData(401, ErrorType.Unauthorized, "modelCompletion.unauthorized")]
    [InlineData(403, ErrorType.Unauthorized, "modelCompletion.unauthorized")]
    [InlineData(404, ErrorType.ExternalDependencyFailure, "modelCompletion.requestFailed")]
    [InlineData(429, ErrorType.ExternalDependencyFailure, "modelCompletion.rateLimited")]
    [InlineData(500, ErrorType.ExternalDependencyFailure, "modelCompletion.providerUnavailable")]
    [InlineData(503, ErrorType.ExternalDependencyFailure, "modelCompletion.providerUnavailable")]
    public async Task CompleteJsonAsync_HttpFailureMapsStatus(
        int statusCode,
        ErrorType errorType,
        string errorCode)
    {
        const string providerBody = "provider body must stay out of the error";
        await using var server = await LoopbackHttpServer.StartAsync(
            (_, _) => Task.FromResult(new LoopbackHttpResponse(statusCode, providerBody)));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, errorType, errorCode);
        Assert.DoesNotContain(providerBody, Assert.Single(result.Errors).Message, StringComparison.Ordinal);
        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>
    ///     Asynchronously rejects malformed completion envelopes.
    /// </summary>
    /// <param name="responseBody">The malformed provider response.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("not json")]
    [InlineData("{\"choices\":[]}")]
    public async Task CompleteJsonAsync_MalformedEnvelopeReturnsStableError(string responseBody)
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            (_, _) => Task.FromResult(SuccessResponseBody(responseBody)));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.malformedResponse");
    }

    /// <summary>
    ///     Asynchronously rejects blank content that did not reach the output-token limit as an empty reply.
    /// </summary>
    /// <param name="responseBody">The provider response with blank content.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("{\"choices\":[{\"message\":{\"content\":null}}]}")]
    [InlineData("{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"content\":\"\"}}]}")]
    [InlineData("{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"content\":\"   \"}}]}")]
    public async Task CompleteJsonAsync_BlankContentWithoutOutputLimitReturnsEmptyReply(string responseBody)
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            (_, _) => Task.FromResult(SuccessResponseBody(responseBody)));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.emptyReply");
    }

    /// <summary>
    ///     Asynchronously reports a reply cut off at the output-token limit and logs the envelope's finish reason and upstream.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_OutputLimitReplyIsFlaggedAndLogged()
    {
        const string body = "{\"id\":\"gen-17\",\"provider\":\"Together\",\"model\":\"provider-model\","
            + "\"choices\":[{\"finish_reason\":\"length\",\"message\":{\"content\":\"Let me analyze\",\"reasoning\":\"abcd\"}}]}";
        await using var server = await LoopbackHttpServer.StartAsync((_, _) => Task.FromResult(SuccessResponseBody(body)));
        using var httpClient = new HttpClient();
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var client = CreateClient(httpClient, CreateOptions(server), logger);

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Data!.StoppedAtOutputLimit);
        var outcome = Assert.Single(logger.Entries, entry => entry.Message.Contains("finished with outcome", StringComparison.Ordinal));
        Assert.Contains("finish reason length, upstream Together, generation gen-17", outcome.Message, StringComparison.Ordinal);
        Assert.Contains("reply characters 14, reasoning characters 4", outcome.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Asynchronously reports a reasoning model's empty reply cut off at the output-token limit as a limited completion
    ///     and logs its finish reason and token counts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_EmptyContentLogsItsEnvelope()
    {
        const string body = "{\"choices\":[{\"finish_reason\":\"length\",\"message\":{\"content\":null,\"reasoning\":\"thinking\"}}],"
            + "\"usage\":{\"completion_tokens\":48000,\"completion_tokens_details\":{\"reasoning_tokens\":48000}}}";
        await using var server = await LoopbackHttpServer.StartAsync((_, _) => Task.FromResult(SuccessResponseBody(body)));
        using var httpClient = new HttpClient();
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var client = CreateClient(httpClient, CreateOptions(server), logger);

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(string.Empty, result.Data!.Text);
        Assert.True(result.Data.StoppedAtOutputLimit);
        var outcome = Assert.Single(logger.Entries, entry => entry.Message.Contains("finished with outcome", StringComparison.Ordinal));
        Assert.Contains("finish reason length", outcome.Message, StringComparison.Ordinal);
        Assert.Contains("reasoning tokens 48000", outcome.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Asynchronously keeps envelope identifiers that are long or carry unexpected characters out of the log.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_UntrustedEnvelopeIdentifiersAreNotLogged()
    {
        var longProvider = new string('p', 65);
        var body = $"{{\"id\":\"secret=\\\"x\\\"\",\"provider\":\"{longProvider}\","
            + "\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"content\":\"{}\"}}]}";
        await using var server = await LoopbackHttpServer.StartAsync((_, _) => Task.FromResult(SuccessResponseBody(body)));
        using var httpClient = new HttpClient();
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var client = CreateClient(httpClient, CreateOptions(server), logger);

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Data!.StoppedAtOutputLimit);
        Assert.All(logger.Entries, entry =>
        {
            Assert.DoesNotContain(longProvider, entry.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("secret=", entry.Message, StringComparison.Ordinal);
        });
    }

    /// <summary>
    ///     Asynchronously forwards non-empty provider content to the caller even when that content is not valid JSON.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_NonEmptyInvalidJsonContentSucceeds()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponse("not-json")));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("not-json", Assert.IsType<ModelCompletionModel>(result.Data).Text);
    }

    /// <summary>
    ///     Asynchronously completes two simultaneous calls on one client instance, each held by the provider until both have
    ///     arrived, and returns each call its own reply.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_TwoConcurrentCallsOnOneClientDoNotInterfere()
    {
        var bothReceived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var received = 0;
        await using var server = await LoopbackHttpServer.StartAsync(async (request, cancellationToken) =>
        {
            if (Interlocked.Increment(ref received) == 2)
            {
                bothReceived.TrySetResult();
            }

            await bothReceived.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            using var body = JsonDocument.Parse(request.Body);
            return SuccessResponse(body.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);
        });
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var first = client.CompleteJsonAsync(new ModelCompletionRequest(SystemMessage, "first payload", 128), CancellationToken.None);
        var second = client.CompleteJsonAsync(new ModelCompletionRequest(SystemMessage, "second payload", 128), CancellationToken.None);
        var results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        Assert.All(results, result => Assert.True(result.IsSuccess));
        Assert.Equal("first payload", results[0].Data!.Text);
        Assert.Equal("second payload", results[1].Data!.Text);
        Assert.Equal(2, server.RequestCount);
    }

    /// <summary>
    ///     Asynchronously returns a timeout result when the provider exceeds the configured request deadline.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_ProviderDelayReturnsTimeoutError()
    {
        var requestReceived = CreateRequestReceivedSignal();
        await using var server = await StartBlockingServerAsync(requestReceived);
        using var httpClient = new HttpClient();
        var options = CreateOptions(server);
        options.RequestTimeout = TimeSpan.FromSeconds(2);
        var client = CreateClient(httpClient, options);

        var completion = client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);
        await WaitForSignalAsync(requestReceived);
        var result = await completion.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.Timeout, "modelCompletion.timeout");
        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>
    ///     Asynchronously preserves caller cancellation as an exception instead of converting it to a timeout result.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_CallerCancellationThrowsCancellationException()
    {
        var requestReceived = CreateRequestReceivedSignal();
        await using var server = await StartBlockingServerAsync(requestReceived);
        using var httpClient = new HttpClient();
        var options = CreateOptions(server);
        options.RequestTimeout = TimeSpan.FromSeconds(10);
        var client = CreateClient(httpClient, options);
        using var cancellation = new CancellationTokenSource();

        var completion = client.CompleteJsonAsync(CreateRequest(), cancellation.Token);
        await WaitForSignalAsync(requestReceived);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => completion.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>
    ///     Asynchronously records caller cancellation without converting it to a provider error.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_CallerCancellationLogsSanitizedOutcome()
    {
        var requestReceived = CreateRequestReceivedSignal();
        await using var server = await StartBlockingServerAsync(requestReceived);
        using var httpClient = new HttpClient();
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var options = CreateOptions(server);
        options.RequestTimeout = TimeSpan.FromSeconds(10);
        var client = CreateClient(httpClient, options, logger);
        using var cancellation = new CancellationTokenSource();

        var completion = client.CompleteJsonAsync(CreateRequest(), cancellation.Token);
        await WaitForSignalAsync(requestReceived);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => completion.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

        Assert.Contains(logger.Entries, entry => entry.Message.Contains("canceled", StringComparison.Ordinal));
        Assert.All(logger.Entries, entry => Assert.DoesNotContain(ApiKey, entry.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Asynchronously rejects a successful provider body that exceeds the transport byte budget.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_OversizedSuccessBodyReturnsMalformedResponse()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponse(new string('a', 4_000))));
        using var httpClient = new HttpClient();
        var options = CreateOptions(server);
        options.MaximumResponseBytes = 512;
        var client = CreateClient(httpClient, options);

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.malformedResponse");
        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>
    ///     Asynchronously preserves HTTP status classification when the error body exceeds the read budget.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_OversizedHttpFailurePreservesStatus()
    {
        const string providerBody = "provider body must stay out of the error";
        await using var server = await LoopbackHttpServer.StartAsync(
            (_, _) => Task.FromResult(new LoopbackHttpResponse(500, new string('e', 8_000) + providerBody)));
        using var httpClient = new HttpClient();
        var options = CreateOptions(server);
        options.MaximumResponseBytes = 64;
        var client = CreateClient(httpClient, options);

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.providerUnavailable");
        Assert.DoesNotContain(providerBody, Assert.Single(result.Errors).Message, StringComparison.Ordinal);
        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>
    ///     Verifies the transport byte budget includes JSON escaping and envelope headroom beyond UTF-8 expansion.
    /// </summary>
    [Fact]
    public void ResponseByteBudgetIncludesEnvelopeAndJsonEscapingBeyondUtf8()
    {
        const int characters = 1_000;
        var budget = ModelCompletionTransportConstants.ResponseByteBudget(characters);

        Assert.True(budget > characters * 4);
        Assert.True(
            budget >= (characters * ModelCompletionTransportConstants.JsonStringExpansionFactor)
            + ModelCompletionTransportConstants.EnvelopeHeadroomBytes);
    }

    /// <summary>
    ///     Asynchronously maps a socket failure to provider-unavailable without exposing transport details.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_SocketFailureReturnsProviderUnavailable()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var baseUrl = new Uri($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/");
        listener.Stop();
        using var httpClient = new HttpClient();
        var client = CreateClient(
            httpClient,
            new ModelCompletionOptions { BaseUrl = baseUrl.ToString(), Model = "fixture-model", ApiKey = ApiKey });

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.providerUnavailable");
    }

    /// <summary>
    ///     Asynchronously maps a response closed before its declared length to provider-unavailable instead of throwing.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_TruncatedResponseBodyReturnsProviderUnavailable()
    {
        var body = SuccessResponse("{\"ok\":true}").Body;
        await using var server = await LoopbackHttpServer.StartAsync(
            (_, _) => Task.FromResult(new LoopbackHttpResponse(200, body, DeclaredContentLength: body.Length + 100)));
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, CreateOptions(server));

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.providerUnavailable");
        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>
    ///     Asynchronously reports missing provider configuration at call time without requiring an HTTP request.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_MissingConfigurationReturnsCallTimeError()
    {
        using var httpClient = new HttpClient();
        var client = CreateClient(httpClient, new ModelCompletionOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.InvalidOperation, "modelCompletion.notConfigured");
    }

    /// <summary>
    ///     Asynchronously rejects an invalid bearer key as call-time configuration without exposing the key.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_InvalidBearerKeyReturnsSafeConfigurationError()
    {
        await using var server = await LoopbackHttpServer.StartAsync(
            static (_, _) => Task.FromResult(SuccessResponse("{\"ok\":true}")));
        const string invalidApiKey = "fixture-secret\r\nX-Leaked: true";
        using var httpClient = new HttpClient();
        var client = CreateClient(
            httpClient,
            new ModelCompletionOptions
            {
                BaseUrl = server.BaseAddress.ToString(),
                Model = "fixture-model",
                ApiKey = invalidApiKey,
            });

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.InvalidOperation, "modelCompletion.notConfigured");
        Assert.DoesNotContain(invalidApiKey, Assert.Single(result.Errors).Message, StringComparison.Ordinal);
        Assert.Equal(0, server.RequestCount);
    }

    /// <summary>
    ///     Asynchronously keeps request and provider content out of adapter log entries.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_LogsOutcomeWithoutSecretsOrBodies()
    {
        const string responseSecret = "provider-response-source-secret";
        await using var server = await LoopbackHttpServer.StartAsync(
            (_, _) => Task.FromResult(SuccessResponse(responseSecret)));
        using var httpClient = new HttpClient();
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var client = CreateClient(httpClient, CreateOptions(server), logger);

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 128),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(logger.Entries, entry => entry.Message.Contains("success", StringComparison.Ordinal));
        Assert.All(
            logger.Entries,
            entry =>
            {
                Assert.DoesNotContain(ApiKey, entry.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(SystemMessage, entry.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(UserMessage, entry.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(responseSecret, entry.Message, StringComparison.Ordinal);
            });
    }

    /// <summary>
    ///     Asynchronously keeps secrets and bodies out of the default typed-client logging pipeline.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_DefaultHttpClientLoggingDoesNotExposeSecretsOrBodies()
    {
        const string responseSecret = "provider-response-source-secret";
        await using var server = await LoopbackHttpServer.StartAsync(
            (_, _) => Task.FromResult(SuccessResponse(responseSecret)));
        using var loggerProvider = new RecordingLoggerProvider();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(loggerProvider));
        services.Configure<ModelCompletionOptions>(options =>
        {
            options.BaseUrl = server.BaseAddress.ToString();
            options.Model = "fixture-model";
            options.ApiKey = ApiKey;
        });
        services.AddModelCompletionInfrastructure();
        using var serviceProvider = services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<IModelCompletionClient>();

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 128),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEmpty(loggerProvider.Entries);
        Assert.All(
            loggerProvider.Entries,
            entry =>
            {
                Assert.DoesNotContain(ApiKey, entry.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(SystemMessage, entry.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(UserMessage, entry.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(responseSecret, entry.Message, StringComparison.Ordinal);
            });
    }

    /// <summary>Asynchronously recognizes provider errors inside both failed and successful HTTP responses.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="body">The provider envelope.</param>
    /// <param name="code">The expected stable application code.</param>
    /// <param name="detail">The expected safe diagnostic detail.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(400, "{\"error\":{\"code\":400,\"message\":\"fixture-model is not a valid model ID\"}}",
        "modelCompletion.requestFailed", "invalid model ID")]
    [InlineData(200, "{\"error\":{\"code\":\"429\",\"message\":\"slow down\"}}",
        "modelCompletion.rateLimited", "429")]
    [InlineData(200, "{\"choices\":[{\"finish_reason\":\"error\",\"error\":{\"code\":502,\"message\":\"JSON error injected into SSE stream\",\"metadata\":{\"error_type\":\"provider_unavailable\"}},\"message\":{\"content\":null}}]}",
        "modelCompletion.providerUnavailable", "JSON error injected into SSE stream")]
    [InlineData(200, "{\"error\":{\"code\":\"invalid_api_key\"}}", "modelCompletion.unauthorized", "invalid_api_key")]
    [InlineData(200, "{\"choices\":[{\"finish_reason\":\"error\",\"message\":{\"content\":\"partial output\"}}]}",
        "modelCompletion.requestFailed", "reported an error")]
    [InlineData(200, "{\"error\":{\"metadata\":{\"error_type\":\"provider_unavailable\"}}}",
        "modelCompletion.providerUnavailable", "provider_unavailable")]
    [InlineData(401, "{\"error\":{\"code\":502}}", "modelCompletion.unauthorized", "502")]
    [InlineData(200, "{\"choices\":[{\"error\":{\"code\":502},\"message\":{\"content\":\"partial output\"}}]}",
        "modelCompletion.providerUnavailable", "502")]
    [InlineData(200, "{\"error\":{\"code\":\"rate_limit_exceeded\"}}", "modelCompletion.rateLimited", "rate_limit_exceeded")]
    [InlineData(200, "{\"error\":{\"code\":\"model_not_found\"}}", "modelCompletion.requestFailed", "invalid model ID")]
    public async Task CompleteJsonAsync_ProviderErrorPreservesSafeDiagnostics(int status, string body, string code, string detail)
    {
        await using var server = await LoopbackHttpServer.StartAsync((_, _) => Task.FromResult(new LoopbackHttpResponse(status, body)));
        using var httpClient = new HttpClient();
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var client = CreateClient(httpClient, CreateOptions(server), logger);

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(code, error.Code);
        Assert.Contains(detail, error.Message, StringComparison.Ordinal);
        Assert.Contains(logger.Entries, entry => entry.Message.Contains(detail, StringComparison.Ordinal));
        if (code is "modelCompletion.providerUnavailable" or "modelCompletion.rateLimited")
        {
            Assert.Contains("A retry may succeed", error.Message, StringComparison.Ordinal);
        }
        else
        {
            Assert.DoesNotContain("A retry may succeed", error.Message, StringComparison.Ordinal);
        }

        Assert.Equal(1, server.RequestCount);
    }

    /// <summary>Asynchronously withholds unrecognized provider text, codes, metadata, and echoed sensitive content.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_ProviderErrorWithholdsUntrustedDetails()
    {
        var sensitive = $"{ApiKey} {SystemMessage} {UserMessage} /Users/private/repository arbitrary-source-fragment\r\nforged log";
        var body = JsonSerializer.Serialize(new
        {
            error = new { code = sensitive, message = sensitive, metadata = new { raw = sensitive, error_type = sensitive } },
        });
        await using var server = await LoopbackHttpServer.StartAsync((_, _) => Task.FromResult(new LoopbackHttpResponse(400, body)));
        using var httpClient = new HttpClient();
        var logger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var client = CreateClient(httpClient, CreateOptions(server), logger);

        var result = await client.CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, "modelCompletion.requestFailed");
        var diagnostics = string.Join("\n", logger.Entries.Select(entry => entry.Message)) + Assert.Single(result.Errors).Message;
        foreach (var secret in new[] { ApiKey, SystemMessage, UserMessage, "/Users/private", "arbitrary-source-fragment", "forged log" })
        {
            Assert.DoesNotContain(secret, diagnostics, StringComparison.Ordinal);
        }
    }

    /// <summary>Asynchronously accepts normal completions with a null error field.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task CompleteJsonAsync_NullErrorDoesNotOverrideCompletion()
    {
        const string body = "{\"error\":null,\"choices\":[{\"message\":{\"content\":\"{}\"}}]}";
        await using var server = await LoopbackHttpServer.StartAsync((_, _) => Task.FromResult(SuccessResponseBody(body)));
        using var httpClient = new HttpClient();

        var result = await CreateClient(httpClient, CreateOptions(server)).CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    /// <summary>
    ///     Verifies transport and JSON parsing exceptions are logged at <c>Debug</c> with exception details.
    /// </summary>
    [Fact]
    public async Task CompleteJsonAsync_TransportAndJsonExceptionsLogAtDebug()
    {
        var transportLogger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        using var transportClient = new HttpClient(new ThrowingHttpMessageHandler(new HttpRequestException("loopback unreachable")));
        var transportResult = await new OpenAiCompatibleModelCompletionClient(
                transportClient,
                Options.Create(new ModelCompletionOptions { BaseUrl = "http://127.0.0.1:1/v1", Model = "fixture-model", ApiKey = ApiKey }),
                transportLogger)
            .CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(transportResult, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.ProviderUnavailable);
        Assert.Contains(
            transportLogger.Entries,
            entry => entry.Level == LogLevel.Debug && entry.Exception is HttpRequestException);

        await using var server = await LoopbackHttpServer.StartAsync((_, _) => Task.FromResult(SuccessResponseBody("{not-json")));
        using var jsonHttpClient = new HttpClient();
        var jsonLogger = new RecordingLogger<OpenAiCompatibleModelCompletionClient>();
        var jsonResult = await new OpenAiCompatibleModelCompletionClient(
                jsonHttpClient,
                Options.Create(CreateOptions(server)),
                jsonLogger)
            .CompleteJsonAsync(CreateRequest(), CancellationToken.None);

        AssertFailure(jsonResult, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.MalformedResponse);
        Assert.Contains(
            jsonLogger.Entries,
            entry => entry.Level == LogLevel.Debug && entry.Exception is JsonException);
    }

    private static TaskCompletionSource CreateRequestReceivedSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static Task WaitForSignalAsync(TaskCompletionSource signal) =>
        signal.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    private static Task<LoopbackHttpServer> StartBlockingServerAsync(TaskCompletionSource requestReceived) =>
        LoopbackHttpServer.StartAsync(async (_, cancellationToken) =>
        {
            requestReceived.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return SuccessResponse("{\"ok\":true}");
        });

    private static ModelCompletionRequest CreateRequest() =>
        new(SystemMessage, UserMessage, 128, ModelReasoningEffort.Low);

    private static ModelCompletionOptions CreateOptions(LoopbackHttpServer server) =>
        new()
        {
            BaseUrl = server.BaseAddress.ToString(),
            Model = "fixture-model",
            ApiKey = ApiKey,
        };

    private static OpenAiCompatibleModelCompletionClient CreateClient(
        HttpClient httpClient,
        ModelCompletionOptions options,
        RecordingLogger<OpenAiCompatibleModelCompletionClient>? logger = null) =>
        new(httpClient, Options.Create(options),
            logger is null ? NullLogger<OpenAiCompatibleModelCompletionClient>.Instance : logger);

    private static LoopbackHttpResponse SuccessResponse(string completionText) =>
        SuccessResponseBody(
            $"{{\"model\":\"provider-model\",\"choices\":[{{\"message\":{{\"content\":{JsonSerializer.Serialize(completionText)}}}}}]}}");

    private static LoopbackHttpResponse SuccessResponseWithUsage(string completionText) =>
        SuccessResponseBody(
            $"{{\"model\":\"provider-model\",\"choices\":[{{\"message\":{{\"content\":{JsonSerializer.Serialize(completionText)}}}}}],"
            + "\"usage\":{\"prompt_tokens\":17,\"completion_tokens\":8,\"prompt_tokens_details\":{\"cached_tokens\":4},"
            + "\"completion_tokens_details\":{\"reasoning_tokens\":3}}}");

    private static LoopbackHttpResponse SuccessResponseBody(string body) => new(200, body);

    private static void AssertFailure(Result<ModelCompletionModel> result, ErrorType errorType, string errorCode)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(errorType, error.Type);
        Assert.Equal(errorCode, error.Code);
        Assert.Null(result.Data);
    }
}
