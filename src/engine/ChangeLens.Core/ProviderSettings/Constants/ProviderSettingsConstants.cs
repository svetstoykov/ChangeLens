namespace ChangeLens.Core.ProviderSettings.Constants;

/// <summary>
///     Provides the stable values for the AI provider contract.
/// </summary>
public static class ProviderSettingsConstants
{
    /// <summary>
    ///     The provider profile schema version supported by the application.
    /// </summary>
    public const int CurrentVersion = 1;

    /// <summary>
    ///     The bundled model catalog schema version supported by the application.
    /// </summary>
    public const int CurrentCatalogVersion = 1;

    /// <summary>
    ///     The source address recorded in the bundled model catalog.
    /// </summary>
    public const string CatalogSource = "https://models.dev/api.json";

    /// <summary>
    ///     The maximum serialized provider profile size in bytes.
    /// </summary>
    public const int MaximumProfileBytes = 8 * 1024;

    /// <summary>
    ///     The minimum revision length in characters.
    /// </summary>
    public const int MinimumRevisionLength = 16;

    /// <summary>
    ///     The maximum revision length in characters.
    /// </summary>
    public const int MaximumRevisionLength = 64;

    /// <summary>
    ///     The maximum model identifier length in characters.
    /// </summary>
    public const int MaximumModelLength = 256;

    /// <summary>
    ///     The maximum API key length in characters.
    /// </summary>
    public const int MaximumApiKeyLength = 1_024;

    /// <summary>
    ///     The smallest accepted local provider port.
    /// </summary>
    public const int MinimumPort = 1;

    /// <summary>
    ///     The largest accepted local provider port.
    /// </summary>
    public const int MaximumPort = 65_535;

    /// <summary>
    ///     The OpenAI provider identifier.
    /// </summary>
    public const string OpenAiProvider = "openai";

    /// <summary>
    ///     The Anthropic provider identifier.
    /// </summary>
    public const string AnthropicProvider = "anthropic";

    /// <summary>
    ///     The Gemini provider identifier.
    /// </summary>
    public const string GeminiProvider = "gemini";

    /// <summary>
    ///     The DeepSeek provider identifier.
    /// </summary>
    public const string DeepSeekProvider = "deepseek";

    /// <summary>
    ///     The OpenRouter provider identifier.
    /// </summary>
    public const string OpenRouterProvider = "openrouter";

    /// <summary>
    ///     The OpenCode provider identifier.
    /// </summary>
    public const string OpenCodeProvider = "opencode";

    /// <summary>
    ///     The local provider identifier.
    /// </summary>
    public const string LocalProvider = "local";

    /// <summary>
    ///     The hosted provider connection identifier.
    /// </summary>
    public const string ApiKeyConnection = "apiKey";

    /// <summary>
    ///     The local provider connection identifier.
    /// </summary>
    public const string LocalConnection = "local";

    /// <summary>
    ///     The JSON property name for the profile schema version.
    /// </summary>
    public const string VersionProperty = "version";

    /// <summary>
    ///     The JSON property name for the caller-supplied profile revision.
    /// </summary>
    public const string RevisionProperty = "revision";

    /// <summary>
    ///     The JSON property name for the provider identifier.
    /// </summary>
    public const string ProviderProperty = "provider";

    /// <summary>
    ///     The JSON property name for the provider connection identifier.
    /// </summary>
    public const string ConnectionProperty = "connection";

    /// <summary>
    ///     The JSON property name for the model identifier.
    /// </summary>
    public const string ModelProperty = "model";

    /// <summary>
    ///     The JSON property name for the context-window token count.
    /// </summary>
    public const string ContextWindowTokensProperty = "contextWindowTokens";

    /// <summary>
    ///     The JSON property name for the maximum output-token count.
    /// </summary>
    public const string MaxOutputTokensProperty = "maxOutputTokens";

    /// <summary>
    ///     The JSON property name for the optional input-token limit.
    /// </summary>
    public const string InputLimitTokensProperty = "inputLimitTokens";

    /// <summary>
    ///     The JSON property name for the optional local provider port.
    /// </summary>
    public const string PortProperty = "port";

    /// <summary>
    ///     The JSON property name for the optional API key.
    /// </summary>
    public const string ApiKeyProperty = "apiKey";

    /// <summary>
    ///     The providers that offer a bundled model catalog.
    /// </summary>
    public static readonly IReadOnlySet<string> CatalogProviders = new HashSet<string>(StringComparer.Ordinal)
    {
        OpenAiProvider,
        AnthropicProvider,
        GeminiProvider,
        DeepSeekProvider,
        OpenRouterProvider,
        OpenCodeProvider,
    };

    /// <summary>
    ///     The providers that accept a model identifier outside the bundled catalog.
    /// </summary>
    public static readonly IReadOnlySet<string> ManualEntryProviders = new HashSet<string>(StringComparer.Ordinal)
    {
        OpenAiProvider,
        AnthropicProvider,
        GeminiProvider,
        DeepSeekProvider,
        OpenRouterProvider,
        LocalProvider,
    };

    /// <summary>
    ///     The providers supported by the application.
    /// </summary>
    public static readonly IReadOnlySet<string> SupportedProviders = new HashSet<string>(StringComparer.Ordinal)
    {
        OpenAiProvider,
        AnthropicProvider,
        GeminiProvider,
        DeepSeekProvider,
        OpenRouterProvider,
        OpenCodeProvider,
        LocalProvider,
    };
}
