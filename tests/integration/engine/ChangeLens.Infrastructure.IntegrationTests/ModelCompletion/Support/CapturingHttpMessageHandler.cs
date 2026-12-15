using System.Net;
using System.Text;

namespace ChangeLens.Infrastructure.IntegrationTests.ModelCompletion.Support;

/// <summary>
///     Captures outgoing request methods, URIs, headers, and bodies and answers each with a fixed completion or a supplied
///     response, for hosts a loopback server cannot stand in for.
/// </summary>
public sealed class CapturingHttpMessageHandler : HttpMessageHandler
{
    private const string Reply = "{\"model\":\"provider-model\",\"choices\":[{\"message\":{\"content\":\"{}\"}}]}";

    private readonly Func<HttpRequestMessage, HttpResponseMessage>? _responder;
    private readonly List<(string Method, Uri Uri, IReadOnlyDictionary<string, string> Headers, string Body)> _requests = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="CapturingHttpMessageHandler" /> class.
    /// </summary>
    /// <param name="responder">
    ///     The response factory for each request, or <see langword="null" /> to answer every request with a fixed successful
    ///     completion.
    /// </param>
    public CapturingHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage>? responder = null)
    {
        this._responder = responder;
    }

    /// <summary>
    ///     Gets the captured request methods, URIs, headers, and bodies in send order.
    /// </summary>
    public IReadOnlyList<(string Method, Uri Uri, IReadOnlyDictionary<string, string> Headers, string Body)> Requests =>
        this._requests;

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in request.Headers)
        {
            headers[header.Key] = string.Join(",", header.Value);
        }

        if (request.Content is not null)
        {
            foreach (var header in request.Content.Headers)
            {
                headers[header.Key] = string.Join(",", header.Value);
            }
        }

        this._requests.Add((request.Method.Method, request.RequestUri!, headers, body));
        if (this._responder is not null)
        {
            return this._responder(request);
        }

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(Reply, Encoding.UTF8, "application/json"),
        };
    }
}
