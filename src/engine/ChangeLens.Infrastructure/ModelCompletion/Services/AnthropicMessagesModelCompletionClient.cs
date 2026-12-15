using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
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
///     Sends one JSON-only completion to the Anthropic Messages endpoint.
/// </summary>
/// <remarks>
///     The adapter performs one HTTP attempt per call and only uses the fixed Anthropic route selected by
///     <see cref="ModelCompletionOptions.Provider" />. It sends an API key, requests a static schema for the response kind,
///     and does not expose provider tools or retry failed requests. Configuration is checked when a call is made so an
///     engine without provider credentials can still start.
/// </remarks>
public sealed class AnthropicMessagesModelCompletionClient : IModelCompletionClient
{
    private static readonly JsonSerializerOptions RequestSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly HttpClient _httpClient;
    private readonly ModelCompletionOptions _options;
    private readonly ILogger<AnthropicMessagesModelCompletionClient> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AnthropicMessagesModelCompletionClient" /> class.
    /// </summary>
    /// <param name="httpClient">The typed HTTP client. Cannot be <see langword="null" />.</param>
    /// <param name="options">The provider settings. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The adapter logger. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="httpClient" />, <paramref name="options" />, or <paramref name="logger" /> is
    ///     <see langword="null" />.
    /// </exception>
    public AnthropicMessagesModelCompletionClient(
        HttpClient httpClient,
        IOptions<ModelCompletionOptions> options,
        ILogger<AnthropicMessagesModelCompletionClient> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options.Value);

        this._httpClient = httpClient;
        this._httpClient.Timeout = Timeout.InfiniteTimeSpan;
        this._options = options.Value;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<ModelCompletionModel>> CompleteJsonAsync(
        ModelCompletionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var startedAt = Stopwatch.GetTimestamp();
        if (string.IsNullOrWhiteSpace(this._options.Provider)
            || !ModelCompletionRouteTable.TryResolve(this._options.Provider, this._options.Port, out var route)
            || route.Protocol != ModelCompletionProtocol.AnthropicMessages)
        {
            return this.FinishFailure(NotConfiguredError(), startedAt, null, null, "notConfigured");
        }

        var model = this._options.Model?.Trim();
        var maximumOutputTokens = this.ResolveMaximumOutputTokens(request.MaximumOutputTokens);
        this._logger.LogInformation(
            "Starting Anthropic Messages completion attempt for model {Model} with maximum output tokens {MaximumOutputTokens}.",
            model,
            maximumOutputTokens);

        if (!TryCreateEndpoint(route.BaseAddress, out var endpoint)
            || string.IsNullOrWhiteSpace(model)
            || !IsSingleLine(model)
            || this._options.RequestTimeout <= TimeSpan.Zero
            || !TryReadApiKey(this._options.ApiKey, out var apiKey))
        {
            return this.FinishFailure(NotConfiguredError(), startedAt, null, null, "notConfigured");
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
                null,
                "inputTooLarge");
        }

        using var schemaDocument = JsonDocument.Parse(ModelCompletionJsonSchemaCatalog.Get(request.ResponseKind));
        var serializedRequest = this.SerializeRequest(request, model, schemaDocument.RootElement, maximumOutputTokens);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(serializedRequest, Encoding.UTF8),
        };
        httpRequest.Content.Headers.ContentType = new MediaTypeHeaderValue(AnthropicMessagesRequestConstants.JsonContentType);
        httpRequest.Headers.TryAddWithoutValidation(AnthropicMessagesRequestConstants.ApiKeyHeaderName, apiKey);
        httpRequest.Headers.TryAddWithoutValidation(AnthropicMessagesRequestConstants.VersionHeaderName, AnthropicMessagesRequestConstants.Version);

        using var timeoutCancellation = new CancellationTokenSource(this._options.RequestTimeout);
        using var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutCancellation.Token);

        try
        {
            using var response = await this._httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                requestCancellation.Token);

            if (!response.IsSuccessStatusCode)
            {
                var error = CreateHttpError((int)response.StatusCode);
                return this.FinishFailure(error, startedAt, (int)response.StatusCode, null, ErrorOutcome(error));
            }

            var responseBody = await this.ReadBoundedResponseBodyAsync(response.Content, requestCancellation.Token);
            var completion = responseBody is null ? null : TryParseCompletion(responseBody, model, this._logger);
            if (completion is null)
            {
                return this.FinishFailure(
                    OperationError.ExternalDependencyFailure(
                        "The model completion provider returned a malformed response.",
                        ModelCompletionErrorCode.MalformedResponse),
                    startedAt,
                    (int)response.StatusCode,
                    null,
                    "malformedResponse");
            }

            var stoppedAtOutputLimit = completion.StopReason == AnthropicMessagesResponseConstants.MaximumTokensStopReason;
            switch (completion.StopReason)
            {
                case AnthropicMessagesResponseConstants.EndTurnStopReason:
                    if (string.IsNullOrWhiteSpace(completion.Text))
                    {
                        return this.FinishFailure(
                            OperationError.ExternalDependencyFailure(
                                "The model completion provider returned an empty reply.",
                                ModelCompletionErrorCode.EmptyReply),
                            startedAt,
                            (int)response.StatusCode,
                            completion,
                            "emptyReply");
                    }

                    break;
                case AnthropicMessagesResponseConstants.MaximumTokensStopReason:
                    break;
                case AnthropicMessagesResponseConstants.RefusalStopReason:
                    return this.FinishFailure(
                        OperationError.ExternalDependencyFailure(
                            "The model completion provider refused to complete the request.",
                            ModelCompletionErrorCode.Refused),
                        startedAt,
                        (int)response.StatusCode,
                        completion,
                        "refused");
                default:
                    return this.FinishFailure(
                        OperationError.ExternalDependencyFailure(
                            "The model completion provider returned a malformed response.",
                            ModelCompletionErrorCode.MalformedResponse),
                        startedAt,
                        (int)response.StatusCode,
                        completion,
                        "malformedResponse");
            }

            var result = Result.Success(new ModelCompletionModel(
                completion.Model,
                completion.Text ?? string.Empty,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                completion.InputTokens,
                completion.OutputTokens,
                completion.CachedInputTokens,
                null,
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
                null,
                "timeout");
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            this._logger.LogDebug(exception, "Anthropic Messages HTTP transport failed.");
            return this.FinishFailure(
                OperationError.ExternalDependencyFailure(
                    "The model completion provider is unavailable.",
                    ModelCompletionErrorCode.ProviderUnavailable),
                startedAt,
                null,
                null,
                "providerUnavailable");
        }
    }

    /// <summary>
    ///     Asynchronously reads a response body up to the configured byte budget.
    /// </summary>
    /// <param name="content">The HTTP response content. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">The token used to cancel the read.</param>
    /// <returns>
    ///     A task whose result is the UTF-8 body, or <see langword="null" /> when the body exceeds the budget.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="content" /> is <see langword="null" />.</exception>
    private async Task<string?> ReadBoundedResponseBodyAsync(HttpContent content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);

        var maximumBytes = this._options.MaximumResponseBytes > 0
            ? this._options.MaximumResponseBytes
            : ModelCompletionTransportConstants.ResponseByteBudget(ModelCompletionTransportConstants.DefaultMaximumOutputCharacters);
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

    private string SerializeRequest(
        ModelCompletionRequest request,
        string model,
        JsonElement schema,
        int maximumOutputTokens)
    {
        IReadOnlyList<AnthropicMessagesMessage> messages =
        [
            new AnthropicMessagesMessage(AnthropicMessagesRequestConstants.UserRole, request.UserMessage),
        ];
        var outputConfig = new AnthropicMessagesOutputConfig(
            new AnthropicMessagesOutputFormat(AnthropicMessagesRequestConstants.JsonSchemaFormatType, schema));
        return JsonSerializer.Serialize(
            new AnthropicMessagesRequest(model, request.SystemMessage, messages, maximumOutputTokens, outputConfig),
            RequestSerializerOptions);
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

    private static bool TryCreateEndpoint(string baseAddress, out Uri endpoint)
    {
        endpoint = null!;
        if (string.IsNullOrWhiteSpace(baseAddress)
            || !Uri.TryCreate(baseAddress.Trim(), UriKind.Absolute, out var baseUri)
            || baseUri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(baseUri.UserInfo))
        {
            return false;
        }

        var builder = new UriBuilder(baseUri)
        {
            Path = baseUri.AbsolutePath.TrimEnd('/') + AnthropicMessagesRequestConstants.MessagesPath,
            Query = string.Empty,
            Fragment = string.Empty,
        };
        endpoint = builder.Uri;
        return true;
    }

    private static bool TryReadApiKey(string? apiKey, out string value)
    {
        value = string.Empty;
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.AsSpan().IndexOfAny('\r', '\n') >= 0)
        {
            return false;
        }

        value = apiKey.Trim();
        return true;
    }

    private static OperationError CreateHttpError(int statusCode)
    {
        if (statusCode == (int)HttpStatusCode.NotFound)
        {
            return OperationError.ExternalDependencyFailure(
                "The model completion provider did not find the requested model.",
                ModelCompletionErrorCode.ModelUnavailable);
        }

        if (statusCode is (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden)
        {
            return OperationError.Unauthorized(
                "The model completion provider rejected the configured credentials.",
                ModelCompletionErrorCode.Unauthorized);
        }

        if (statusCode == 429)
        {
            return OperationError.ExternalDependencyFailure(
                "The model completion provider rate limit was reached.",
                ModelCompletionErrorCode.RateLimited);
        }

        return statusCode >= (int)HttpStatusCode.InternalServerError
            ? OperationError.ExternalDependencyFailure(
                "The model completion provider is unavailable.",
                ModelCompletionErrorCode.ProviderUnavailable)
            : OperationError.ExternalDependencyFailure(
                $"The model completion request failed with HTTP status {statusCode}.",
                ModelCompletionErrorCode.RequestFailed);
    }

    private static string ErrorOutcome(OperationError error) => error.Code switch
    {
        ModelCompletionErrorCode.Unauthorized => "unauthorized",
        ModelCompletionErrorCode.RateLimited => "rateLimited",
        ModelCompletionErrorCode.ProviderUnavailable => "providerUnavailable",
        ModelCompletionErrorCode.ModelUnavailable => "modelUnavailable",
        ModelCompletionErrorCode.InputTooLarge => "inputTooLarge",
        ModelCompletionErrorCode.Refused => "refused",
        _ => "requestFailed",
    };

    private Result<ModelCompletionModel> FinishFailure(
        OperationError error,
        long startedAt,
        int? statusCode,
        ParsedAnthropicMessagesCompletion? envelope,
        string outcome)
    {
        this.LogOutcome(startedAt, outcome, error.Code, statusCode, envelope);
        return Result.Fail<ModelCompletionModel>(error);
    }

    private void LogOutcome(
        long startedAt,
        string outcome,
        string? errorCode,
        int? statusCode,
        ParsedAnthropicMessagesCompletion? envelope)
    {
        this._logger.LogInformation(
            "Anthropic Messages attempt finished with outcome {Outcome}, error code {ErrorCode}, HTTP status {StatusCode}, "
            + "elapsed {ElapsedMilliseconds:0.000} ms, stop reason {StopReason}, input tokens {InputTokens}, output tokens "
            + "{OutputTokens}, cached input tokens {CachedInputTokens}, reply characters {ReplyCharacters}.",
            outcome, errorCode, statusCode, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, envelope?.StopReason,
            envelope?.InputTokens, envelope?.OutputTokens, envelope?.CachedInputTokens, envelope?.Text?.Length);
    }

    private static ParsedAnthropicMessagesCompletion? TryParseCompletion(
        string responseBody,
        string configuredModel,
        ILogger<AnthropicMessagesModelCompletionClient> logger)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty(AnthropicMessagesResponseConstants.ContentProperty, out var content)
                || content.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var text = new StringBuilder();
            foreach (var block in content.EnumerateArray())
            {
                if (block.ValueKind == JsonValueKind.Object
                    && string.Equals(
                        ReadString(block, AnthropicMessagesResponseConstants.ContentTypeProperty),
                        AnthropicMessagesResponseConstants.TextBlockType,
                        StringComparison.Ordinal)
                    && TryReadString(block, AnthropicMessagesResponseConstants.TextProperty, out var blockText))
                {
                    text.Append(blockText);
                }
            }

            var usage = root.TryGetProperty(AnthropicMessagesResponseConstants.UsageProperty, out var usageElement)
                && usageElement.ValueKind == JsonValueKind.Object
                ? usageElement
                : (JsonElement?)null;
            var responseModel = ReadIdentifier(root, AnthropicMessagesResponseConstants.ModelProperty) ?? configuredModel;
            return new ParsedAnthropicMessagesCompletion(
                responseModel,
                text.ToString(),
                ReadNullableInt(usage, AnthropicMessagesResponseConstants.InputTokensProperty),
                ReadNullableInt(usage, AnthropicMessagesResponseConstants.OutputTokensProperty),
                ReadNullableInt(usage, AnthropicMessagesResponseConstants.CacheReadInputTokensProperty),
                ReadIdentifier(root, AnthropicMessagesResponseConstants.StopReasonProperty));
        }
        catch (JsonException exception)
        {
            logger.LogDebug(exception, "Failed to parse Anthropic Messages response JSON.");
            return null;
        }
    }

    private static bool TryReadString(JsonElement parent, string name, out string value)
    {
        value = string.Empty;
        if (parent.ValueKind != JsonValueKind.Object
            || !parent.TryGetProperty(name, out var element)
            || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString()!;
        return true;
    }

    private static string? ReadString(JsonElement parent, string name) =>
        TryReadString(parent, name, out var value) ? value : null;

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
}
