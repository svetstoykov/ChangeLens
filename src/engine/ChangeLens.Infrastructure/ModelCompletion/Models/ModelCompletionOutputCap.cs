namespace ChangeLens.Infrastructure.ModelCompletion.Models;

/// <summary>
///     Defines the request field that carries a route's output-token cap.
/// </summary>
internal enum ModelCompletionOutputCap
{
    /// <summary>
    ///     The cap is sent as <c>max_completion_tokens</c>.
    /// </summary>
    MaximumCompletionTokens,

    /// <summary>
    ///     The cap is sent as <c>max_tokens</c>.
    /// </summary>
    MaximumTokens,
}
