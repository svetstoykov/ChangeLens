using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Text;
using ChangeLens.Core.Analysis.Shared.Constants;
using ChangeLens.Core.ModelCompletion.Constants;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.ModelCompletion.Constants;
using ChangeLens.Infrastructure.ModelCompletion.Helpers;
using ChangeLens.Infrastructure.ModelCompletion.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelCompletionModel = ChangeLens.Core.ModelCompletion.Models.ModelCompletion;

namespace ChangeLens.Infrastructure.ModelCompletion.Services;

/// <summary>
///     Sends one JSON-only completion to an OpenAI-compatible chat-completions endpoint.
/// </summary>
/// <remarks>
///     The adapter performs one HTTP attempt per call. A selected provider resolves to one fixed destination from
///     Infrastructure; without a selected provider it uses the configured base address. It does not expose provider tools
///     or retry failed requests. Configuration is checked when a call is made so an engine without provider credentials can
///     still start.
/// </remarks>
public sealed class OpenAiCompatibleModelCompletionClient : IModelCompletionClient, IDisposable
{
    private static readonly JsonSerializerOptions RequestSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly HttpClient _httpClient;
    private readonly IHttpClientFactory? _httpClientFactory;
    private readonly Lazy<HttpClient> _localHttpClient;
    private readonly bool _ownsLocalHttpClient;
    private readonly ModelCompletionOptions _options;
    private readonly ILogger<OpenAiCompatibleModelCompletionClient> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="OpenAiCompatibleModelCompletionClient" /> class.
    /// </summary>
    /// <param name="httpClient">The typed HTTP client. Cannot be <see langword="null" />.</param>
    /// <param name="options">The provider settings. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The adapter logger. Cannot be <see langword="null" />.</param>
    /// <param name="httpClientFactory">
    ///     The HTTP client factory that provides the proxy-free local transport, or <see langword="null" /> to reuse
    ///     <paramref name="httpClient" /> for the local route.
    /// </param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="httpClient" />, <paramref name="options" />, or <paramref name="logger" /> is
    ///     <see langword="null" />.
    /// </exception>
    public OpenAiCompatibleModelCompletionClient(
        HttpClient httpClient,
        IOptions<ModelCompletionOptions> options,
        ILogger<OpenAiCompatibleModelCompletionClient> logger,
        IHttpClientFactory? httpClientFactory = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options.Value);

        this._httpClient = httpClient;
        this._httpClient.Timeout = Timeout.InfiniteTimeSpan;
        this._httpClientFactory = httpClientFactory;
        this._ownsLocalHttpClient = httpClientFactory is not null;
        this._localHttpClient = new Lazy<HttpClient>(this.CreateLocalHttpClient, LazyThreadSafetyMode.ExecutionAndPublication);
        this._options = options.Value;
        this._logger = logger;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (this._ownsLocalHttpClient && this._localHttpClient.IsValueCreated)
        {
            this._localHttpClient.Value.Dispose();
        }
    }

    /// <inheritdoc />
    public async Task<Result<ModelCompletionModel>> CompleteJsonAsync(
        ModelCompletionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var startedAt = Stopwatch.GetTimestamp();
        ModelCompletionRoute? route = null;
        if (!string.IsNullOrWhiteSpace(this._options.Provider))
        {
            if (!ModelCompletionRouteTable.TryResolve(this._options.Provider, this._options.Port, out var resolvedRoute)
                || resolvedRoute.Protocol != ModelCompletionProtocol.ChatCompletions)
            {
                return this.FinishFailure(NotConfiguredError(), startedAt, null, "notConfigured");
            }

            route = resolvedRoute;
        }

        var model = route is null
            ? (request.Model ?? this._options.Model)?.Trim()
            : this._options.Model?.Trim();
        var maximumOutputTokens = this.ResolveMaximumOutputTokens(request.MaximumOutputTokens);
        this._logger.LogInformation(
            "Starting model completion attempt for model {Model} with maximum output tokens {MaximumOutputTokens}.",
            model,
            maximumOutputTokens);

        if (!TryCreateEndpoint(route?.BaseAddress ?? this._options.BaseUrl, out var endpoint)
            || string.IsNullOrWhiteSpace(model)
            || (route is not null && !IsSingleLine(model))
            || this._options.RequestTimeout <= TimeSpan.Zero)
        {
            return this.FinishFailure(NotConfiguredError(), startedAt, null, "notConfigured");
        }

        AuthenticationHeaderValue? authorization = null;
        if (route is null || route.Authentication == ModelCompletionAuthentication.Bearer)
        {
            if (!TryCreateAuthorizationHeader(this._options.ApiKey, out var parsedAuthorization))
            {
                return this.FinishFailure(NotConfiguredError(), startedAt, null, "notConfigured");
            }

            authorization = parsedAuthorization;
        }

        if (route is not null
            && route.Authentication == ModelCompletionAuthentication.Bearer
            && endpoint.Scheme != Uri.UriSchemeHttps)
        {
            return this.FinishFailure(NotConfiguredError(), startedAt, null, "notConfigured");
        }

        if (this._options.InputLimitTokens is > 0
            && EstimateInputTokens(request.SystemMessage, request.UserMessage) > this._options.InputLimitTokens.Value)
        {
            return this.FinishFailure(
                OperationError.UnprocessableInput(
                    "The model completion input exceeds the declared input-token limit.",
                    ModelCompletionErrorCode.InputTooLarge),
                startedAt,
                null,
                "inputTooLarge");
        }

        var serializedRequest = this.SerializeRequest(request, model, route, maximumOutputTokens);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(serializedRequest, Encoding.UTF8, "application/json"),
        };
        if (authorization is not null)
        {
            httpRequest.Headers.Authorization = authorization;
        }

        if (route?.IsOpenRouter == true || (route is null && IsOpenRouterEndpoint(endpoint)))
        {
            httpRequest.Headers.TryAddWithoutValidation(
                OpenRouterAttributionConstants.RefererHeaderName,
                OpenRouterAttributionConstants.Referer);
            httpRequest.Headers.TryAddWithoutValidation(
                OpenRouterAttributionConstants.TitleHeaderName,
                OpenRouterAttributionConstants.Title);
        }

        var httpClient = route?.IsLocal == true ? this._localHttpClient.Value : this._httpClient;
        using var timeoutCancellation = new CancellationTokenSource(this._options.RequestTimeout);
        using var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutCancellation.Token);

        try
        {
            using var response = await httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                requestCancellation.Token);

            if (!response.IsSuccessStatusCode)
            {
                var error = await this.ReadHttpErrorAsync(
                    response, requestCancellation.Token, cancellationToken, route is not null);
                return this.FinishFailure(error, startedAt, (int)response.StatusCode, ErrorOutcome(error));
            }

            var responseBody = await this.ReadBoundedResponseBodyAsync(response.Content, requestCancellation.Token);
            var providerError = TryParseProviderError(responseBody, response.StatusCode, this._logger, route is not null);
            if (providerError is not null)
            {
                return this.FinishFailure(providerError, startedAt, (int)response.StatusCode, ErrorOutcome(providerError));
            }

            var completion = responseBody is null ? null : TryParseCompletion(responseBody, model, this._logger);
            if (completion is null)
            {
                return this.FinishFailure(
                    OperationError.ExternalDependencyFailure(
                        "The model completion provider returned a malformed response.",
                        ModelCompletionErrorCode.MalformedResponse),
                    startedAt,
                    (int)response.StatusCode,
                    "malformedResponse",
                    completion);
            }

            var stoppedAtOutputLimit = completion.FinishReason == CompletionEnvelopeConstants.OutputLimitFinishReason;
            if (string.IsNullOrWhiteSpace(completion.Text) && !stoppedAtOutputLimit)
            {
                return this.FinishFailure(
                    OperationError.ExternalDependencyFailure(
                        "The model completion provider returned an empty reply.",
                        ModelCompletionErrorCode.EmptyReply),
                    startedAt,
                    (int)response.StatusCode,
                    "emptyReply",
                    completion);
            }

            var result = Result.Success(new ModelCompletionModel(
                completion.Model,
                completion.Text ?? string.Empty,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                completion.InputTokens,
                completion.OutputTokens,
                completion.CachedInputTokens,
                completion.ReasoningTokens,
                stoppedAtOutputLimit));
            this.LogOutcome(startedAt, "success", null, (int)response.StatusCode, completion);
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            this.LogOutcome(startedAt, "canceled", null, null, null);
            throw;
        }
        catch (OperationCanceledException) when (timeoutCancellation.IsCancellationRequested)
        {
            return this.FinishFailure(
                OperationError.Timeout(
                    "The model completion provider exceeded its allowed time.",
                    ModelCompletionErrorCode.Timeout),
                startedAt,
                null,
                "timeout");
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            this._logger.LogDebug(exception, "Model completion HTTP transport failed.");
            return this.FinishFailure(
                OperationError.ExternalDependencyFailure(
                    "The model completion provider is unavailable.",
                    ModelCompletionErrorCode.ProviderUnavailable),
                startedAt,
                null,
                "providerUnavailable");
        }
    }

    /// <summary>
    ///     Asynchronously reads a provider body up to the configured byte budget and optional lower limit.
    /// </summary>
    /// <param name="content">The HTTP response content. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">The token used to cancel the read.</param>
    /// <param name="byteLimit">An additional byte limit, or <see langword="null" /> for the configured budget.</param>
    /// <returns>
    ///     A task whose result is the UTF-8 body, or <see langword="null" /> when the body exceeds the budget.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="content" /> is <see langword="null" />.</exception>
    private async Task<string?> ReadBoundedResponseBodyAsync(HttpContent content, CancellationToken cancellationToken, int? byteLimit = null)
    {
        ArgumentNullException.ThrowIfNull(content);

        var maximumBytes = this._options.MaximumResponseBytes > 0
            ? this._options.MaximumResponseBytes
            : ModelCompletionTransportConstants.ResponseByteBudget(ModelCompletionTransportConstants.DefaultMaximumOutputCharacters);
        maximumBytes = Math.Min(maximumBytes, byteLimit ?? maximumBytes);
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        var total = 0;
        while (true)
        {
            var read = await stream.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, (long)maximumBytes - total + 1)), cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > maximumBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    // Error bodies are optional diagnostics: a failed read must not hide the known HTTP failure or caller cancellation.
    private async Task<OperationError> ReadHttpErrorAsync(
        HttpResponseMessage response,
        CancellationToken requestCancellation,
        CancellationToken callerCancellation,
        bool providerSelected)
    {
        try
        {
            var body = await this.ReadBoundedResponseBodyAsync(response.Content, requestCancellation, ProviderErrorConstants.MaximumBodyBytes);
            return TryParseProviderError(body, response.StatusCode, this._logger, providerSelected)
                ?? CreateHttpError(response.StatusCode, providerSelected);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or OperationCanceledException)
        {
            callerCancellation.ThrowIfCancellationRequested();
            this._logger.LogDebug(exception, "Reading model completion error response body failed.");
            return CreateHttpError(response.StatusCode, providerSelected);
        }
    }

    private string SerializeRequest(
        ModelCompletionRequest request,
        string model,
        ModelCompletionRoute? route,
        int maximumOutputTokens)
    {
        IReadOnlyList<OpenAiCompatibleChatMessage> messages =
        [
            new OpenAiCompatibleChatMessage(OpenAiCompatibleRequestConstants.SystemRole, request.SystemMessage),
            new OpenAiCompatibleChatMessage(OpenAiCompatibleRequestConstants.UserRole, request.UserMessage),
        ];
        var responseFormat = new OpenAiCompatibleResponseFormat(ModelCompletionResponseFormatConstants.JsonObjectType);
        if (route is null || route.IsOpenRouter)
        {
            return JsonSerializer.Serialize(
                new OpenAiCompatibleChatCompletionRequest(
                    model,
                    messages,
                    maximumOutputTokens,
                    responseFormat,
                    request.ReasoningEffort is null ? 0 : null,
                    request.ReasoningEffort?.ToString().ToLowerInvariant(),
                    this.CreateProviderPreferences()),
                RequestSerializerOptions);
        }

        var usesCompletionTokens = route.OutputCap == ModelCompletionOutputCap.MaximumCompletionTokens;
        return JsonSerializer.Serialize(
            new OpenAiCompatibleDirectChatCompletionRequest(
                model,
                messages,
                usesCompletionTokens ? maximumOutputTokens : null,
                usesCompletionTokens ? null : maximumOutputTokens,
                responseFormat),
            RequestSerializerOptions);
    }

    private HttpClient CreateLocalHttpClient()
    {
        if (this._httpClientFactory is null)
        {
            return this._httpClient;
        }

        var client = this._httpClientFactory.CreateClient(ModelCompletionRouteConstants.LocalHttpClientName);
        client.Timeout = Timeout.InfiniteTimeSpan;
        return client;
    }

    private int ResolveMaximumOutputTokens(int requested) =>
        this._options.MaximumOutputTokens is > 0
            ? Math.Min(requested, this._options.MaximumOutputTokens.Value)
            : requested;

    private static OperationError NotConfiguredError() =>
        OperationError.InvalidOperation("Model completion is not configured.", ModelCompletionErrorCode.NotConfigured);

    private static long EstimateInputTokens(string systemMessage, string userMessage) =>
        (long)Math.Ceiling(((long)systemMessage.Length + userMessage.Length) / ModelBudgetConstants.CharactersPerToken);

    private static bool IsSingleLine(string value) => value.AsSpan().IndexOfAny('\r', '\n') < 0;

    // Unknown orderings and blank names are dropped, so a misconfigured value leaves OpenRouter's default routing in place.
    private OpenRouterProviderPreferences? CreateProviderPreferences()
    {
        var sort = this._options.OpenRouterSort?.Trim().ToLowerInvariant();
        sort = OpenRouterRoutingConstants.Sorts.Contains(sort) ? sort : null;
        string[] ignore = [.. this._options.OpenRouterIgnore.Select(name => name.Trim()).Where(name => name.Length > 0)];
        return sort is null && ignore.Length == 0 ? null : new OpenRouterProviderPreferences(sort, ignore.Length == 0 ? null : ignore);
    }

    private Result<ModelCompletionModel> FinishFailure(
        OperationError error,
        long startedAt,
        int? statusCode,
        string outcome,
        ParsedModelCompletion? envelope = null)
    {
        this.LogOutcome(startedAt, outcome, error.Code, statusCode, envelope, error.Message);
        return Result.Fail<ModelCompletionModel>(error);
    }

    private void LogOutcome(
        long startedAt,
        string outcome,
        string? errorCode,
        int? statusCode,
        ParsedModelCompletion? envelope,
        string? failureDetail = null)
    {
        this._logger.LogInformation(
            "Model completion attempt finished with outcome {Outcome}, error code {ErrorCode}, HTTP status {StatusCode}, "
            + "elapsed {ElapsedMilliseconds:0.000} ms, finish reason {FinishReason}, upstream {Upstream}, generation {GenerationId}, "
            + "input tokens {InputTokens}, output tokens {OutputTokens}, cached input tokens {CachedInputTokens}, "
            + "reasoning tokens {ReasoningTokens}, reply characters {ReplyCharacters}, reasoning characters {ReasoningCharacters}, "
            + "failure detail {FailureDetail}.",
            outcome, errorCode, statusCode, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, envelope?.FinishReason,
            envelope?.Upstream, envelope?.GenerationId, envelope?.InputTokens, envelope?.OutputTokens, envelope?.CachedInputTokens,
            envelope?.ReasoningTokens, envelope?.Text?.Length, envelope?.ReasoningCharacters, failureDetail);
    }

    // Only recognized fields become diagnostics. Arbitrary provider prose and metadata may echo source text or credentials.
    private static OperationError? TryParseProviderError(
        string? body,
        HttpStatusCode httpStatus,
        ILogger<OpenAiCompatibleModelCompletionClient> logger,
        bool providerSelected)
    {
        if (body is null)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (root.TryGetProperty(ProviderErrorConstants.Error, out var error) && error.ValueKind is not JsonValueKind.Null)
            {
                return CreateProviderError(error, httpStatus, providerSelected);
            }

            if (root.TryGetProperty(ProviderErrorConstants.Choices, out var choices)
                && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
            {
                var choice = choices[0];
                if (choice.ValueKind == JsonValueKind.Object)
                {
                    if (choice.TryGetProperty(ProviderErrorConstants.Error, out error) && error.ValueKind is not JsonValueKind.Null)
                    {
                        return CreateProviderError(error, httpStatus, providerSelected);
                    }

                    if (ReadString(choice, ProviderErrorConstants.FinishReason) == ProviderErrorConstants.Error)
                    {
                        return CreateProviderError(default, httpStatus, providerSelected);
                    }
                }
            }
        }
        catch (JsonException exception)
        {
            logger.LogDebug(exception, "Failed to parse provider error response JSON.");
        }

        return null;
    }

    private static OperationError CreateProviderError(JsonElement error, HttpStatusCode httpStatus, bool providerSelected)
    {
        var code = ReadString(error, ProviderErrorConstants.Code);
        var numericCode = ReadNullableInt(error, ProviderErrorConstants.Code);
        if (numericCode is null && int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedCode))
        {
            numericCode = parsedCode;
        }

        numericCode = numericCode is >= 400 and <= 599 ? numericCode : null;
        var knownCode = RecognizeProviderCode(code);
        var errorType = error.ValueKind == JsonValueKind.Object && error.TryGetProperty(ProviderErrorConstants.Metadata, out var metadata)
            ? RecognizeProviderCode(ReadString(metadata, ProviderErrorConstants.ErrorType))
            : null;
        var providerStatus = numericCode ?? StatusForProviderCode(knownCode) ?? StatusForProviderCode(errorType);
        // A failed HTTP status remains authoritative; embedded codes classify errors inside successful HTTP envelopes.
        var effectiveStatus = (int)httpStatus >= 400 ? httpStatus : (HttpStatusCode)(providerStatus ?? 400);
        var mapped = CreateHttpError(effectiveStatus, providerSelected);
        var detail = "The provider reported an error.";
        var message = ReadString(error, ProviderErrorConstants.Message);
        if (knownCode == ProviderErrorConstants.ModelNotFound
            || message?.EndsWith(" is not a valid model ID", StringComparison.Ordinal) == true)
        {
            detail = "The provider rejected an invalid model ID. Check the configured model identifier.";
        }
        else if (message == "JSON error injected into SSE stream")
        {
            detail = "JSON error injected into SSE stream.";
        }

        var providerCode = numericCode?.ToString(CultureInfo.InvariantCulture) ?? knownCode ?? "unrecognized";
        var retry = effectiveStatus is HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout
            ? " A retry may succeed; no automatic retry was attempted."
            : string.Empty;
        var summary = (int)httpStatus < 400 && mapped.Code == ModelCompletionErrorCode.RequestFailed
            ? "The model completion provider reported a failure."
            : mapped.Message;
        var diagnostic = $"{summary} {detail} Provider code: {providerCode}; type: {errorType ?? "unrecognized"}.{retry}";
        return new OperationError(diagnostic, mapped.Type, mapped.Code);
    }

    private static string? ReadString(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string? RecognizeProviderCode(string? code) => code switch
    {
        ProviderErrorConstants.InvalidApiKey or ProviderErrorConstants.RateLimitExceeded or ProviderErrorConstants.ProviderUnavailable
            or ProviderErrorConstants.ModelNotFound or ProviderErrorConstants.InvalidRequestError => code,
        _ => null,
    };

    private static int? StatusForProviderCode(string? code) => code switch
    {
        ProviderErrorConstants.InvalidApiKey => 401,
        ProviderErrorConstants.RateLimitExceeded => 429,
        ProviderErrorConstants.ProviderUnavailable => 503,
        ProviderErrorConstants.ModelNotFound => 404,
        ProviderErrorConstants.InvalidRequestError => 400,
        _ => null,
    };

    private static bool TryCreateEndpoint(string? baseUrl, out Uri endpoint)
    {
        endpoint = null!;
        if (string.IsNullOrWhiteSpace(baseUrl)
            || !Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(baseUri.UserInfo))
        {
            return false;
        }

        var builder = new UriBuilder(baseUri)
        {
            Path = baseUri.AbsolutePath.TrimEnd('/') + ModelCompletionRouteConstants.ChatCompletionsPath,
            Query = string.Empty,
            Fragment = string.Empty,
        };
        endpoint = builder.Uri;
        return true;
    }

    private static bool IsOpenRouterEndpoint(Uri endpoint) =>
        string.Equals(endpoint.Host, OpenRouterAttributionConstants.Host, StringComparison.OrdinalIgnoreCase)
        || endpoint.Host.EndsWith($".{OpenRouterAttributionConstants.Host}", StringComparison.OrdinalIgnoreCase);

    private static bool TryCreateAuthorizationHeader(string? apiKey, out AuthenticationHeaderValue authorization)
    {
        authorization = null!;
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.AsSpan().IndexOfAny('\r', '\n') >= 0)
        {
            return false;
        }

        if (!AuthenticationHeaderValue.TryParse($"Bearer {apiKey.Trim()}", out var parsedAuthorization)
            || parsedAuthorization is null
            || !string.Equals(parsedAuthorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        authorization = parsedAuthorization;
        return true;
    }

    private static OperationError CreateHttpError(HttpStatusCode statusCode, bool providerSelected)
    {
        if (providerSelected && statusCode == HttpStatusCode.NotFound)
        {
            return OperationError.ExternalDependencyFailure(
                "The model completion provider did not find the requested model.",
                ModelCompletionErrorCode.ModelUnavailable);
        }

        if (statusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return OperationError.Unauthorized(
                "The model completion provider rejected the configured credentials.",
                ModelCompletionErrorCode.Unauthorized);
        }

        if (statusCode == (HttpStatusCode)429)
        {
            return OperationError.ExternalDependencyFailure(
                "The model completion provider rate limit was reached.",
                ModelCompletionErrorCode.RateLimited);
        }

        return statusCode >= HttpStatusCode.InternalServerError
            ? OperationError.ExternalDependencyFailure(
                "The model completion provider is unavailable.",
                ModelCompletionErrorCode.ProviderUnavailable)
            : OperationError.ExternalDependencyFailure(
                $"The model completion request failed with HTTP status {(int)statusCode}.",
                ModelCompletionErrorCode.RequestFailed);
    }

    private static string ErrorOutcome(OperationError error) => error.Code switch
    {
        ModelCompletionErrorCode.Unauthorized => "unauthorized",
        ModelCompletionErrorCode.RateLimited => "rateLimited",
        ModelCompletionErrorCode.ProviderUnavailable => "providerUnavailable",
        ModelCompletionErrorCode.ModelUnavailable => "modelUnavailable",
        ModelCompletionErrorCode.InputTooLarge => "inputTooLarge",
        _ => "requestFailed",
    };

    // Returns null when the envelope has no first choice with a message; a message without usable content still returns its metadata.
    private static ParsedModelCompletion? TryParseCompletion(
        string responseBody,
        string configuredModel,
        ILogger<OpenAiCompatibleModelCompletionClient> logger)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("choices", out var choices)
                || choices.ValueKind != JsonValueKind.Array
                || choices.GetArrayLength() == 0)
            {
                return null;
            }

            var firstChoice = choices[0];
            if (firstChoice.ValueKind != JsonValueKind.Object
                || !firstChoice.TryGetProperty("message", out var message)
                || message.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var text = ReadString(message, "content");
            var reasoningCharacters = ReadString(message, CompletionEnvelopeConstants.Reasoning)?.Length ?? 0;
            var model = root.TryGetProperty("model", out var modelElement)
                && modelElement.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(modelElement.GetString())
                ? modelElement.GetString()!
                : configuredModel;
            var usage = root.TryGetProperty("usage", out var usageElement)
                && usageElement.ValueKind == JsonValueKind.Object
                ? usageElement
                : (JsonElement?)null;
            var inputTokens = ReadNullableInt(usage, "prompt_tokens");
            var outputTokens = ReadNullableInt(usage, "completion_tokens");
            var cachedInputTokens = ReadNestedNullableInt(usage, "prompt_tokens_details", "cached_tokens");
            var reasoningTokens = ReadNestedNullableInt(usage, "completion_tokens_details", "reasoning_tokens");
            return new ParsedModelCompletion(
                model,
                text,
                inputTokens,
                outputTokens,
                cachedInputTokens,
                reasoningTokens,
                ReadIdentifier(firstChoice, ProviderErrorConstants.FinishReason),
                ReadIdentifier(root, CompletionEnvelopeConstants.Provider),
                ReadIdentifier(root, CompletionEnvelopeConstants.Id),
                reasoningCharacters);
        }
        catch (JsonException exception)
        {
            logger.LogDebug(exception, "Failed to parse model completion response JSON.");
            return null;
        }
    }

    // Only short plain identifiers are kept, so a provider cannot place source text or credentials in the log through these fields.
    private static string? ReadIdentifier(JsonElement parent, string name)
    {
        var value = ReadString(parent, name);
        return value is { Length: > 0 and <= CompletionEnvelopeConstants.MaximumIdentifierLength }
            && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.' or ' ' or '/' or ':')
            ? value
            : null;
    }

    private static int? ReadNullableInt(JsonElement? parent, string propertyName)
    {
        if (parent is not { ValueKind: JsonValueKind.Object } value
            || !value.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.Number
            || !property.TryGetInt32(out var result))
        {
            return null;
        }

        return result;
    }

    private static int? ReadNestedNullableInt(JsonElement? parent, string objectName, string propertyName)
    {
        if (parent is not { ValueKind: JsonValueKind.Object } value
            || !value.TryGetProperty(objectName, out var child)
            || child.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return ReadNullableInt(child, propertyName);
    }
}
