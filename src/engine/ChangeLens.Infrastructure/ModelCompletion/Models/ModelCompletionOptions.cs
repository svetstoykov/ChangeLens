using ChangeLens.Infrastructure.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Holds the engine-only settings for one OpenAI-compatible model completion provider.
/// </summary>
public sealed class ModelCompletionOptions
{
    /// <summary>
    ///     Gets or sets the selected provider identifier, or <see langword="null" /> to use <see cref="BaseUrl" />.
    /// </summary>
    /// <remarks>
    ///     A selected provider resolves to one fixed destination in Infrastructure. The configured <see cref="BaseUrl" /> is
    ///     ignored while a provider is selected.
    /// </remarks>
    public string? Provider { get; set; }

    /// <summary>
    ///     Gets or sets the local provider port, or <see langword="null" /> when no local provider is selected.
    /// </summary>
    public int? Port { get; set; }

    /// <summary>
    ///     Gets or sets the declared maximum output-token count, or <see langword="null" /> when none is declared.
    /// </summary>
    /// <remarks>
    ///     Each request is capped at the smaller of this value and the role's requested output-token limit.
    /// </remarks>
    public int? MaximumOutputTokens { get; set; }

    /// <summary>
    ///     Gets or sets the declared input-token limit, or <see langword="null" /> when none is declared.
    /// </summary>
    /// <remarks>
    ///     The client estimates input tokens from the system and user message characters and fails before sending when the
    ///     estimate exceeds this limit.
    /// </remarks>
    public int? InputLimitTokens { get; set; }

    /// <summary>
    ///     Gets or sets the provider base URL, or <see langword="null" /> when no provider is configured.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    ///     Gets or sets the provider model slug, or <see langword="null" /> when no provider is configured.
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    ///     Gets or sets the provider API key read from the configured key file, or <see langword="null" /> when none is available.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    ///     Gets or sets the maximum time allowed for one provider request. The default is two minutes.
    /// </summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>
    ///     Gets or sets the OpenRouter upstream ordering (<c>price</c>, <c>throughput</c>, or <c>latency</c>), or
    ///     <see langword="null" /> for OpenRouter's default. Set it only when the provider is OpenRouter, directly or through a proxy.
    /// </summary>
    public string? OpenRouterSort { get; set; }

    /// <summary>
    ///     Gets or sets the OpenRouter upstream names never to route to. Set them only when the provider is OpenRouter.
    /// </summary>
    public IReadOnlyList<string> OpenRouterIgnore { get; set; } = [];

    /// <summary>
    ///     Gets or sets the maximum number of bytes read from a successful provider response body.
    /// </summary>
    /// <remarks>
    ///     The default covers the curator output-character cap with JSON-escape and envelope headroom.
    /// </remarks>
    public int MaximumResponseBytes { get; set; } =
        ModelCompletionTransportConstants.ResponseByteBudget(ModelCompletionTransportConstants.DefaultMaximumOutputCharacters);
}
