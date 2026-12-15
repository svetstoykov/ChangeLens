namespace ChangeLens.Infrastructure.ModelCompletion.Constants;

/// <summary>
///     Defines the recognized fields and stop reasons of an Anthropic Messages response.
/// </summary>
internal static class AnthropicMessagesResponseConstants
{
    /// <summary>
    ///     The response content-block array member.
    /// </summary>
    internal const string ContentProperty = "content";

    /// <summary>
    ///     The content-block type member.
    /// </summary>
    internal const string ContentTypeProperty = "type";

    /// <summary>
    ///     The content-block text member.
    /// </summary>
    internal const string TextProperty = "text";

    /// <summary>
    ///     The content-block type value for a text block.
    /// </summary>
    internal const string TextBlockType = "text";

    /// <summary>
    ///     The response model member.
    /// </summary>
    internal const string ModelProperty = "model";

    /// <summary>
    ///     The stop-reason member.
    /// </summary>
    internal const string StopReasonProperty = "stop_reason";

    /// <summary>
    ///     The stop reason that marks a completed reply.
    /// </summary>
    internal const string EndTurnStopReason = "end_turn";

    /// <summary>
    ///     The stop reason that marks a reply cut off at the output-token limit.
    /// </summary>
    internal const string MaximumTokensStopReason = "max_tokens";

    /// <summary>
    ///     The stop reason that marks a provider refusal.
    /// </summary>
    internal const string RefusalStopReason = "refusal";

    /// <summary>
    ///     The usage member.
    /// </summary>
    internal const string UsageProperty = "usage";

    /// <summary>
    ///     The usage input-token member.
    /// </summary>
    internal const string InputTokensProperty = "input_tokens";

    /// <summary>
    ///     The usage output-token member.
    /// </summary>
    internal const string OutputTokensProperty = "output_tokens";

    /// <summary>
    ///     The usage cached-input-token member.
    /// </summary>
    internal const string CacheReadInputTokensProperty = "cache_read_input_tokens";
}
