namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Defines how a fixed provider route authenticates a request.
/// </summary>
internal enum ModelCompletionAuthentication
{
    /// <summary>
    ///     The route sends no credentials.
    /// </summary>
    None,

    /// <summary>
    ///     The route sends the configured key as bearer credentials.
    /// </summary>
    Bearer,

    /// <summary>
    ///     The route sends the configured key as Anthropic API-key credentials.
    /// </summary>
    AnthropicApiKey,
}
