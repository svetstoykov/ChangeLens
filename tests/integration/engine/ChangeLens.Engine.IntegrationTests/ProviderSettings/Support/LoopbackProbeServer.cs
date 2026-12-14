using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings.Support;

/// <summary>
///     Serves one controlled OpenAI-compatible completion over a real loopback TCP socket for the local provider route.
/// </summary>
internal sealed class LoopbackProbeServer : IAsyncDisposable
{
    private const int MaximumHeaderBytes = 64 * 1024;
    private const int MaximumBodyBytes = 1024 * 1024;

    private readonly TcpListener _listener;
    private readonly string _responseBody;
    private readonly HttpStatusCode _statusCode;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly List<string> _requestBodies = [];
    private readonly List<IReadOnlyDictionary<string, string>> _requestHeaders = [];
    private readonly Task _acceptLoop;

    private LoopbackProbeServer(string responseBody, HttpStatusCode statusCode)
    {
        this._responseBody = responseBody;
        this._statusCode = statusCode;
        this._listener = new TcpListener(IPAddress.Loopback, 0);
        this._listener.Start();
        this.Port = ((IPEndPoint)this._listener.LocalEndpoint).Port;
        this._acceptLoop = this.AcceptLoopAsync();
    }

    /// <summary>Gets the selected loopback port.</summary>
    internal int Port { get; }

    /// <summary>Gets the bodies received by the server, in arrival order.</summary>
    internal IReadOnlyList<string> RequestBodies => this._requestBodies.ToArray();

    /// <summary>Gets the headers received by the server, in arrival order.</summary>
    internal IReadOnlyList<IReadOnlyDictionary<string, string>> RequestHeaders => this._requestHeaders.ToArray();

    /// <summary>Starts a loopback server that answers every completion with the supplied status and body.</summary>
    /// <param name="responseBody">The JSON body returned with the supplied status code.</param>
    /// <param name="statusCode">The HTTP status code every completion receives.</param>
    /// <returns>The started server.</returns>
    internal static LoopbackProbeServer Start(string responseBody, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new(responseBody, statusCode);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await this._shutdown.CancelAsync();
        this._listener.Stop();
        try
        {
            await this._acceptLoop;
        }
        catch (OperationCanceledException) when (this._shutdown.IsCancellationRequested)
        {
        }
        finally
        {
            this._shutdown.Dispose();
        }
    }

    private async Task AcceptLoopAsync()
    {
        try
        {
            while (!this._shutdown.IsCancellationRequested)
            {
                var client = await this._listener.AcceptTcpClientAsync(this._shutdown.Token);
                _ = this.ServeAsync(client);
            }
        }
        catch (OperationCanceledException) when (this._shutdown.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException) when (this._shutdown.IsCancellationRequested)
        {
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                await using var stream = client.GetStream();
                var (headers, body) = await ReadRequestAsync(stream);
                lock (this._requestHeaders)
                {
                    this._requestHeaders.Add(headers);
                    this._requestBodies.Add(body);
                }

                var bodyBytes = Encoding.UTF8.GetBytes(this._responseBody);
                var response = Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 {(int)this._statusCode} {ReasonPhrase(this._statusCode)}\r\n"
                    + "Content-Type: application/json\r\n"
                    + $"Content-Length: {bodyBytes.Length}\r\n"
                    + "Connection: close\r\n\r\n");
                await stream.WriteAsync(response);
                await stream.WriteAsync(bodyBytes);
                await stream.FlushAsync();
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or ObjectDisposedException)
            {
            }
        }
    }

    private static async Task<(IReadOnlyDictionary<string, string> Headers, string Body)> ReadRequestAsync(
        NetworkStream stream)
    {
        var buffer = new List<byte>();
        var headerEnd = -1;
        while (headerEnd < 0)
        {
            var chunk = new byte[4096];
            var read = await stream.ReadAsync(chunk);
            if (read == 0)
            {
                throw new EndOfStreamException("The loopback client closed the request before sending headers.");
            }

            buffer.AddRange(chunk.AsSpan(0, read).ToArray());
            headerEnd = FindHeaderEnd(buffer);
            if (buffer.Count > MaximumHeaderBytes)
            {
                throw new InvalidDataException("The loopback request headers exceeded the test bound.");
            }
        }

        var headerText = Encoding.ASCII.GetString(buffer.ToArray(), 0, headerEnd);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in headerText.Split("\r\n").Skip(1))
        {
            var separator = line.IndexOf(':');
            if (separator > 0)
            {
                headers[line[..separator].Trim()] = line[(separator + 1)..].Trim();
            }
        }

        var contentLength = headers.TryGetValue("Content-Length", out var lengthText)
            && int.TryParse(lengthText, out var parsedLength)
            ? parsedLength
            : 0;
        if (contentLength < 0 || contentLength > MaximumBodyBytes)
        {
            throw new InvalidDataException("The loopback request body exceeded the test bound.");
        }

        var bodyStart = headerEnd + 4;
        var bodyBytes = buffer.Skip(bodyStart).ToList();
        while (bodyBytes.Count < contentLength)
        {
            var chunk = new byte[Math.Min(4096, contentLength - bodyBytes.Count)];
            var read = await stream.ReadAsync(chunk);
            if (read == 0)
            {
                throw new EndOfStreamException("The loopback client closed the request before sending its body.");
            }

            bodyBytes.AddRange(chunk.AsSpan(0, read).ToArray());
        }

        return (headers, Encoding.UTF8.GetString(bodyBytes.ToArray(), 0, contentLength));
    }

    private static string ReasonPhrase(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.OK => "OK",
        HttpStatusCode.BadRequest => "Bad Request",
        HttpStatusCode.Unauthorized => "Unauthorized",
        HttpStatusCode.NotFound => "Not Found",
        HttpStatusCode.TooManyRequests => "Too Many Requests",
        HttpStatusCode.InternalServerError => "Internal Server Error",
        HttpStatusCode.ServiceUnavailable => "Service Unavailable",
        _ => statusCode.ToString(),
    };

    private static int FindHeaderEnd(List<byte> buffer)
    {
        for (var index = 0; index <= buffer.Count - 4; index++)
        {
            if (buffer[index] == '\r' && buffer[index + 1] == '\n'
                && buffer[index + 2] == '\r' && buffer[index + 3] == '\n')
            {
                return index;
            }
        }

        return -1;
    }
}
