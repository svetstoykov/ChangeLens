namespace ChangeLens.Infrastructure.ModelCompletion.Constants;

/// <summary>
///     Defines the HTTP and JSON members of an Anthropic Messages request.
/// </summary>
internal static class AnthropicMessagesRequestConstants
{
    /// <summary>
    ///     The Messages path appended once to the Anthropic base address.
    /// </summary>
    internal const string MessagesPath = "/messages";

    /// <summary>
    ///     The header that carries the Anthropic API key.
    /// </summary>
    internal const string ApiKeyHeaderName = "x-api-key";

    /// <summary>
    ///     The header that carries the Anthropic API version.
    /// </summary>
    internal const string VersionHeaderName = "anthropic-version";

    /// <summary>
    ///     The Anthropic API version sent with every request.
    /// </summary>
    internal const string Version = "2023-06-01";

    /// <summary>
    ///     The JSON media type sent as the request content type.
    /// </summary>
    internal const string JsonContentType = "application/json";

    /// <summary>
    ///     The model member.
    /// </summary>
    internal const string ModelProperty = "model";

    /// <summary>
    ///     The top-level system instruction member.
    /// </summary>
    internal const string SystemProperty = "system";

    /// <summary>
    ///     The messages member.
    /// </summary>
    internal const string MessagesProperty = "messages";

    /// <summary>
    ///     The output-token cap member.
    /// </summary>
    internal const string MaximumTokensProperty = "max_tokens";

    /// <summary>
    ///     The structured-output configuration member.
    /// </summary>
    internal const string OutputConfigProperty = "output_config";

    /// <summary>
    ///     The structured-output format member.
    /// </summary>
    internal const string FormatProperty = "format";

    /// <summary>
    ///     The structured-output format type member.
    /// </summary>
    internal const string FormatTypeProperty = "type";

    /// <summary>
    ///     The structured-output schema member.
    /// </summary>
    internal const string SchemaProperty = "schema";

    /// <summary>
    ///     The JSON-schema format type value.
    /// </summary>
    internal const string JsonSchemaFormatType = "json_schema";

    /// <summary>
    ///     The message role member.
    /// </summary>
    internal const string RoleProperty = "role";

    /// <summary>
    ///     The message content member.
    /// </summary>
    internal const string ContentProperty = "content";

    /// <summary>
    ///     The user message role.
    /// </summary>
    internal const string UserRole = "user";
}
