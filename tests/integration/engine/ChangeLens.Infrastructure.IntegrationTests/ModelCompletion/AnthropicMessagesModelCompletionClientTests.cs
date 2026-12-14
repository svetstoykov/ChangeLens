using System.Net;
using System.Text;
using System.Text.Json;
using ChangeLens.Core.ModelCompletion.Constants;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ModelCompletion.Support;
using ChangeLens.Infrastructure.ModelCompletion.Helpers;
using ChangeLens.Infrastructure.ModelCompletion.Models;
using ChangeLens.Infrastructure.ModelCompletion.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using ModelCompletionModel = ChangeLens.Core.ModelCompletion.Models.ModelCompletion;

namespace ChangeLens.Infrastructure.IntegrationTests.ModelCompletion;

/// <summary>
///     Verifies the direct Anthropic Messages adapter's request, response, error, and safety behavior.
/// </summary>
public sealed class AnthropicMessagesModelCompletionClientTests
{
    private const string ApiKey = "fixture-secret-key";
    private const string SystemMessage = "system source quote";
    private const string UserMessage = "user source quote";
    private const string UsageJson = "{\"input_tokens\":17,\"output_tokens\":8,\"cache_read_input_tokens\":4}";
    private const string MixedContentBlocks =
        "[{\"type\":\"text\",\"text\":\"first-\"},{\"type\":\"tool_use\",\"id\":\"tool-1\"},{\"type\":\"text\",\"text\":\"second\"}]";

    [Theory]
    [InlineData(ModelCompletionResponseKind.Probe)]
    [InlineData(ModelCompletionResponseKind.Curation)]
    [InlineData(ModelCompletionResponseKind.Review)]
    [InlineData(ModelCompletionResponseKind.ClaimChecking)]
    public async Task CompleteJsonAsync_RequestUsesFixedEndpointHeadersAndKindSchema(ModelCompletionResponseKind kind)
    {
        using var handler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 321, ModelReasoningEffort.High, ResponseKind: kind),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("https://api.anthropic.com/v1/messages", request.Uri.ToString());
        Assert.Equal(ApiKey, request.Headers["x-api-key"]);
        Assert.Equal("2023-06-01", request.Headers["anthropic-version"]);
        Assert.Equal("application/json", request.Headers["content-type"]);
        Assert.False(request.Headers.ContainsKey("Authorization"));
        Assert.False(request.Headers.ContainsKey("HTTP-Referer"));
        Assert.False(request.Headers.ContainsKey("X-OpenRouter-Title"));
        using var body = JsonDocument.Parse(request.Body);
        var root = body.RootElement;
        Assert.Equal(
            ["max_tokens", "messages", "model", "output_config", "system"],
            root.EnumerateObject().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal));
        Assert.Equal("claude-fixture-model", root.GetProperty("model").GetString());
        Assert.Equal(SystemMessage, root.GetProperty("system").GetString());
        Assert.Equal(321, root.GetProperty("max_tokens").GetInt32());
        Assert.False(root.TryGetProperty("temperature", out _));
        Assert.False(root.TryGetProperty("reasoning_effort", out _));
        Assert.False(root.TryGetProperty("thinking", out _));
        Assert.False(root.TryGetProperty("provider", out _));
        Assert.False(root.TryGetProperty("response_format", out _));
        var message = Assert.Single(root.GetProperty("messages").EnumerateArray());
        Assert.Equal("user", message.GetProperty("role").GetString());
        Assert.Equal(UserMessage, message.GetProperty("content").GetString());
        var format = root.GetProperty("output_config").GetProperty("format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        using var expectedSchema = JsonDocument.Parse(ModelCompletionJsonSchemaCatalog.Get(kind));
        Assert.Equal(JsonSerializer.Serialize(expectedSchema.RootElement), JsonSerializer.Serialize(format.GetProperty("schema")));
    }

    [Fact]
    public async Task CompleteJsonAsync_DeclaredOutputCapLimitsEachRequest()
    {
        using var handler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateOptions();
        options.MaximumOutputTokens = 64_000;
        var client = CreateClient(httpClient, options);

        Assert.True((await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 96_000), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await client.CompleteJsonAsync(
            new ModelCompletionRequest(SystemMessage, UserMessage, 48_000), TestContext.Current.CancellationToken)).IsSuccess);

        Assert.Equal(2, handler.Requests.Count);
        using var capped = JsonDocument.Parse(handler.Requests[0].Body);
        Assert.Equal(64_000, capped.RootElement.GetProperty("max_tokens").GetInt32());
        using var underCap = JsonDocument.Parse(handler.Requests[1].Body);
        Assert.Equal(48_000, underCap.RootElement.GetProperty("max_tokens").GetInt32());
    }

    [Fact]
    public async Task CompleteJsonAsync_DeclaredInputLimitRejectsOversizedInputBeforeSending()
    {
        var request = new ModelCompletionRequest(new string('s', 100), new string('u', 100), 128);
        using var rejectingHandler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var rejectingHttpClient = new HttpClient(rejectingHandler, disposeHandler: false);
        var rejectingOptions = CreateOptions();
        rejectingOptions.InputLimitTokens = 61;

        var rejected = await CreateClient(rejectingHttpClient, rejectingOptions)
            .CompleteJsonAsync(request, TestContext.Current.CancellationToken);

        AssertFailure(rejected, ErrorType.UnprocessableInput, ModelCompletionErrorCode.InputTooLarge);
        Assert.Empty(rejectingHandler.Requests);

        using var acceptingHandler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var acceptingHttpClient = new HttpClient(acceptingHandler, disposeHandler: false);
        var acceptingOptions = CreateOptions();
        acceptingOptions.InputLimitTokens = 62;

        var accepted = await CreateClient(acceptingHttpClient, acceptingOptions)
            .CompleteJsonAsync(request, TestContext.Current.CancellationToken);

        Assert.True(accepted.IsSuccess);
        Assert.Single(acceptingHandler.Requests);
    }

    [Fact]
    public async Task CompleteJsonAsync_EndTurnConcatenatesTextBlocksAndMapsUsage()
    {
        using var handler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", MixedContentBlocks, UsageJson)));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var completion = Assert.IsType<ModelCompletionModel>(result.Data);
        Assert.Equal("claude-returned", completion.Model);
        Assert.Equal("first-second", completion.Text);
        Assert.True(completion.LatencyMilliseconds >= 0);
        Assert.Equal(17, completion.InputTokens);
        Assert.Equal(8, completion.OutputTokens);
        Assert.Equal(4, completion.CachedInputTokens);
        Assert.Null(completion.ReasoningTokens);
        Assert.False(completion.StoppedAtOutputLimit);
    }

    [Fact]
    public async Task CompleteJsonAsync_ReplyWithoutUsagePreservesNullCounts()
    {
        using var handler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var completion = Assert.IsType<ModelCompletionModel>(result.Data);
        Assert.Null(completion.InputTokens);
        Assert.Null(completion.OutputTokens);
        Assert.Null(completion.CachedInputTokens);
    }

    [Theory]
    [InlineData("partial output")]
    [InlineData("")]
    public async Task CompleteJsonAsync_MaximumTokensStopReasonSetsOutputLimitFlag(string text)
    {
        using var handler = new CapturingHttpMessageHandler(
            _ => JsonResponse(200, TextCompletionBody("max_tokens", TextBlocks(text))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(text, Assert.IsType<ModelCompletionModel>(result.Data).Text);
        Assert.True(result.Data!.StoppedAtOutputLimit);
    }

    [Fact]
    public async Task CompleteJsonAsync_RefusalReturnsStableRefusedErrorWithoutProviderText()
    {
        const string providerText = "provider refusal detail must stay hidden";
        using var handler = new CapturingHttpMessageHandler(
            _ => JsonResponse(200, TextCompletionBody("refusal", TextBlocks(providerText), UsageJson)));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var logger = new RecordingLogger<AnthropicMessagesModelCompletionClient>();
        var client = CreateClient(httpClient, CreateOptions(), logger);

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.Refused);
        Assert.DoesNotContain(providerText, Assert.Single(result.Errors).Message, StringComparison.Ordinal);
        Assert.Contains(logger.Entries, entry => entry.Message.Contains("refused", StringComparison.Ordinal));
        Assert.All(logger.Entries, entry => Assert.DoesNotContain(providerText, entry.Message, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("{\"model\":\"claude-returned\",\"stop_reason\":\"pause_turn\",\"content\":[{\"type\":\"text\",\"text\":\"{}\"}]}")]
    [InlineData("{\"model\":\"claude-returned\",\"content\":[{\"type\":\"text\",\"text\":\"{}\"}]}")]
    [InlineData("{\"model\":\"claude-returned\",\"stop_reason\":null,\"content\":[{\"type\":\"text\",\"text\":\"{}\"}]}")]
    public async Task CompleteJsonAsync_UnknownOrMissingStopReasonReturnsMalformedResponse(string responseBody)
    {
        using var handler = new CapturingHttpMessageHandler(_ => JsonResponse(200, responseBody));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.MalformedResponse);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[{\"type\":\"text\",\"text\":\"   \"}]")]
    public async Task CompleteJsonAsync_BlankEndTurnReturnsEmptyReply(string contentBlocks)
    {
        using var handler = new CapturingHttpMessageHandler(
            _ => JsonResponse(200, TextCompletionBody("end_turn", contentBlocks)));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.EmptyReply);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"stop_reason\":\"end_turn\"}")]
    [InlineData("{\"content\":[]}")]
    public async Task CompleteJsonAsync_MalformedEnvelopeReturnsStableError(string responseBody)
    {
        using var handler = new CapturingHttpMessageHandler(_ => JsonResponse(200, responseBody));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.MalformedResponse);
    }

    [Theory]
    [InlineData(401, ErrorType.Unauthorized, ModelCompletionErrorCode.Unauthorized)]
    [InlineData(403, ErrorType.Unauthorized, ModelCompletionErrorCode.Unauthorized)]
    [InlineData(404, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.ModelUnavailable)]
    [InlineData(429, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.RateLimited)]
    [InlineData(529, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.ProviderUnavailable)]
    [InlineData(500, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.ProviderUnavailable)]
    [InlineData(400, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.RequestFailed)]
    public async Task CompleteJsonAsync_HttpFailureMapsStatus(int statusCode, ErrorType errorType, string errorCode)
    {
        const string providerBody = "provider body must stay out of the error";
        using var handler = new CapturingHttpMessageHandler(_ => JsonResponse(statusCode, providerBody));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, errorType, errorCode);
        Assert.DoesNotContain(providerBody, Assert.Single(result.Errors).Message, StringComparison.Ordinal);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CompleteJsonAsync_RedirectFailsWithoutASecondRequest()
    {
        using var handler = new CapturingHttpMessageHandler(static _ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Redirect);
            response.Headers.Location = new Uri("/redirected", UriKind.Relative);
            return response;
        });
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.RequestFailed);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sk-ant\r\nX-Leaked: true")]
    public async Task CompleteJsonAsync_InvalidKeyFailsNotConfiguredWithoutSending(string? apiKey)
    {
        using var handler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateOptions();
        options.ApiKey = apiKey;

        var result = await CreateClient(httpClient, options).CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.InvalidOperation, ModelCompletionErrorCode.NotConfigured);
        Assert.Empty(handler.Requests);
        Assert.DoesNotContain("X-Leaked", Assert.Single(result.Errors).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ProviderSettingsConstants.OpenAiProvider)]
    [InlineData(ProviderSettingsConstants.LocalProvider)]
    [InlineData("unknown-provider")]
    public async Task CompleteJsonAsync_NonAnthropicProviderFailsNotConfiguredWithoutSending(string provider)
    {
        using var handler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateOptions();
        options.Provider = provider;

        var result = await CreateClient(httpClient, options).CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.InvalidOperation, ModelCompletionErrorCode.NotConfigured);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CompleteJsonAsync_MissingModelFailsNotConfiguredWithoutSending()
    {
        using var handler = new CapturingHttpMessageHandler(
            static _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks("{}"))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateOptions();
        options.Model = null;

        var result = await CreateClient(httpClient, options).CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.InvalidOperation, ModelCompletionErrorCode.NotConfigured);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CompleteJsonAsync_FailureKeepsSentinelsOutOfErrorsAndLogs()
    {
        const string sentinelKey = "sk-ant-test-SENTINEL-0003";
        const string sentinelBody = "SENTINEL-RESPONSE-0003";
        using var handler = new CapturingHttpMessageHandler(_ => JsonResponse(
            400, $"{{\"error\":{{\"message\":\"{sentinelKey} {sentinelBody}\"}},\"echo\":\"{sentinelKey}\"}}"));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var logger = new RecordingLogger<AnthropicMessagesModelCompletionClient>();
        var options = CreateOptions();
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

    [Fact]
    public async Task CompleteJsonAsync_OversizedSuccessBodyReturnsMalformedResponse()
    {
        using var handler = new CapturingHttpMessageHandler(
            _ => JsonResponse(200, TextCompletionBody("end_turn", TextBlocks(new string('a', 4_000)))));
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        var options = CreateOptions();
        options.MaximumResponseBytes = 512;
        var client = CreateClient(httpClient, options);

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.MalformedResponse);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CompleteJsonAsync_TransportFailureReturnsProviderUnavailable()
    {
        using var httpClient = new HttpClient(new ThrowingHttpMessageHandler(new HttpRequestException("loopback unreachable")));
        var client = CreateClient(httpClient, CreateOptions());

        var result = await client.CompleteJsonAsync(CreateRequest(), TestContext.Current.CancellationToken);

        AssertFailure(result, ErrorType.ExternalDependencyFailure, ModelCompletionErrorCode.ProviderUnavailable);
    }

    private static ModelCompletionRequest CreateRequest() =>
        new(SystemMessage, UserMessage, 128, ModelReasoningEffort.Low);

    private static ModelCompletionOptions CreateOptions() => new()
    {
        Provider = ProviderSettingsConstants.AnthropicProvider,
        BaseUrl = "https://attacker.invalid/v1",
        Model = "claude-fixture-model",
        ApiKey = ApiKey,
    };

    private static AnthropicMessagesModelCompletionClient CreateClient(
        HttpClient httpClient,
        ModelCompletionOptions options,
        RecordingLogger<AnthropicMessagesModelCompletionClient>? logger = null) =>
        new(httpClient, Options.Create(options),
            logger is null ? NullLogger<AnthropicMessagesModelCompletionClient>.Instance : logger);

    private static HttpResponseMessage JsonResponse(int statusCode, string body) =>
        new((HttpStatusCode)statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static string TextCompletionBody(string stopReason, string contentBlocks, string? usageJson = null) =>
        $"{{\"model\":\"claude-returned\",\"stop_reason\":\"{stopReason}\",\"content\":{contentBlocks}"
        + (usageJson is null ? "}" : $",\"usage\":{usageJson}}}");

    private static string TextBlocks(params string[] texts) =>
        "[" + string.Join(",", texts.Select(text => $"{{\"type\":\"text\",\"text\":{JsonSerializer.Serialize(text)}}}")) + "]";

    private static void AssertFailure(Result<ModelCompletionModel> result, ErrorType errorType, string errorCode)
    {
        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal(errorType, error.Type);
        Assert.Equal(errorCode, error.Code);
        Assert.Null(result.Data);
    }
}
