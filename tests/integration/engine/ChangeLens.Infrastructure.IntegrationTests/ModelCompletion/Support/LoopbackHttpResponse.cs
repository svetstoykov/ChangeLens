namespace ChangeLens.Infrastructure.IntegrationTests.ModelCompletion.Support;

/// <summary>
///     Represents one response returned by the loopback provider. A <paramref name="DeclaredContentLength" /> larger than the
///     body makes the server close the connection before the declared length arrives.
/// </summary>
/// <param name="StatusCode">The HTTP response status.</param>
/// <param name="Body">The response body text.</param>
/// <param name="ContentType">The response content type.</param>
/// <param name="DeclaredContentLength">The optional content-length override.</param>
/// <param name="Headers">Additional response headers, or <see langword="null" /> for none.</param>
public sealed record LoopbackHttpResponse(
    int StatusCode,
    string Body,
    string ContentType = "application/json",
    int? DeclaredContentLength = null,
    IReadOnlyDictionary<string, string>? Headers = null);
