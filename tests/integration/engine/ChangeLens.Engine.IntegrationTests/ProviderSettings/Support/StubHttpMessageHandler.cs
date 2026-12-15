using System.Net;
using System.Text;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings.Support;

/// <summary>
///     Captures outgoing provider requests and answers each with a caller-supplied response, so a hosted route can be
///     exercised through the real route table and adapter without contacting the fixed destination.
/// </summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
    private readonly List<CapturedRequest> _requests = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="StubHttpMessageHandler" /> class.
    /// </summary>
    /// <param name="responder">The response factory invoked for each request.</param>
    internal StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        ArgumentNullException.ThrowIfNull(responder);
        this._responder = responder;
    }

    /// <summary>
    ///     Initializes a handler that answers every request with one status code and body.
    /// </summary>
    /// <param name="statusCode">The status code every request receives.</param>
    /// <param name="responseBody">The JSON body every request receives.</param>
    internal StubHttpMessageHandler(HttpStatusCode statusCode, string responseBody)
        : this(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(responseBody, Encoding.UTF8, "application/json"),
        })
    {
    }

    /// <summary>Gets the captured requests in send order.</summary>
    internal IReadOnlyList<CapturedRequest> Requests => this._requests.ToArray();

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in request.Headers)
        {
            headers[header.Key] = string.Join(",", header.Value);
        }

        this._requests.Add(new CapturedRequest(request.Method.Method, request.RequestUri!, headers, body));
        return this._responder(request);
    }

    /// <summary>Describes one captured provider request.</summary>
    /// <param name="Method">The HTTP method.</param>
    /// <param name="Uri">The absolute destination.</param>
    /// <param name="Headers">The request headers.</param>
    /// <param name="Body">The serialized request body.</param>
    internal sealed record CapturedRequest(
        string Method,
        Uri Uri,
        IReadOnlyDictionary<string, string> Headers,
        string Body);
}
