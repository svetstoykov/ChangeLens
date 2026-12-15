namespace ChangeLens.Core.ModelCompletion.Constants;

/// <summary>
///     Provides stable error codes for model completion provider calls.
/// </summary>
public static class ModelCompletionErrorCode
{
    /// <summary>Identifies a completion provider that is missing required configuration.</summary>
    public const string NotConfigured = "modelCompletion.notConfigured";

    /// <summary>Identifies a provider that rejected the configured credentials.</summary>
    public const string Unauthorized = "modelCompletion.unauthorized";

    /// <summary>Identifies a provider rate-limit response.</summary>
    public const string RateLimited = "modelCompletion.rateLimited";

    /// <summary>Identifies a provider request that failed with an unclassified HTTP status.</summary>
    public const string RequestFailed = "modelCompletion.requestFailed";

    /// <summary>Identifies a request whose estimated input exceeds the declared input-token limit.</summary>
    public const string InputTooLarge = "modelCompletion.inputTooLarge";

    /// <summary>Identifies a provider that did not find the requested model.</summary>
    public const string ModelUnavailable = "modelCompletion.modelUnavailable";

    /// <summary>Identifies a provider or network failure that makes the completion unavailable.</summary>
    public const string ProviderUnavailable = "modelCompletion.providerUnavailable";

    /// <summary>Identifies a provider response that does not contain one usable completion.</summary>
    public const string MalformedResponse = "modelCompletion.malformedResponse";

    /// <summary>Identifies a provider response whose completion is blank without having reached the output-token limit.</summary>
    public const string EmptyReply = "modelCompletion.emptyReply";

    /// <summary>Identifies a provider refusal to complete the request.</summary>
    public const string Refused = "modelCompletion.refused";

    /// <summary>Identifies a provider request that exceeded its configured timeout.</summary>
    public const string Timeout = "modelCompletion.timeout";
}
