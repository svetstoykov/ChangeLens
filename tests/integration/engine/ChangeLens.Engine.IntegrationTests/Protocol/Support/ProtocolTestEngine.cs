using System.Diagnostics;
using System.Text.Json;
using Xunit.Sdk;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol.Support;

/// <summary>
///     Owns a real Engine child process for protocol tests and deletes its local state when disposed.
/// </summary>
internal sealed class ProtocolTestEngine : IAsyncDisposable
{
    private readonly Process _process;
    private readonly TemporaryDirectory _localStateDirectory;

    private ProtocolTestEngine(Process process, TemporaryDirectory localStateDirectory)
    {
        this._process = process;
        this._localStateDirectory = localStateDirectory;
    }

    /// <summary>Gets the owned Engine process for capacity sampling.</summary>
    public Process Process => this._process;

    /// <summary>Gets the Engine's redirected standard input.</summary>
    public StreamWriter StandardInput => this._process.StandardInput;

    /// <summary>Gets the Engine's redirected standard output.</summary>
    public StreamReader StandardOutput => this._process.StandardOutput;

    /// <summary>Gets the Engine's redirected standard error; available only when the Engine was started with it redirected.</summary>
    public StreamReader StandardError => this._process.StandardError;

    /// <summary>Gets the temporary local-state directory that owns the provider profile.</summary>
    public string LocalStateDirectory => this._localStateDirectory.DirectoryPath;

    /// <summary>Gets the Engine process exit code after it exits.</summary>
    public int ExitCode => this._process.ExitCode;

    /// <summary>Asynchronously writes one raw protocol line to the Engine.</summary>
    /// <param name="line">The line to write, which may be malformed on purpose.</param>
    /// <returns>A task that represents the write.</returns>
    public Task WriteLineAsync(string line) => this._process.StandardInput.WriteLineAsync(line);

    /// <summary>Asynchronously reads and parses the next protocol response line.</summary>
    /// <param name="timeout">The maximum wait, or <see langword="null" /> for 35 seconds.</param>
    /// <returns>The parsed response.</returns>
    public async Task<JsonDocument> ReadResponseAsync(TimeSpan? timeout = null) =>
        JsonDocument.Parse(await this.ReadResponseLineAsync(timeout));

    /// <summary>Asynchronously reads the next nonblank protocol response line.</summary>
    /// <param name="timeout">The maximum wait, or <see langword="null" /> for 35 seconds.</param>
    /// <returns>The raw response line.</returns>
    public async Task<string> ReadResponseLineAsync(TimeSpan? timeout = null)
    {
        var responseLine = await this._process.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken)
            .AsTask()
            .WaitAsync(timeout ?? TimeSpan.FromSeconds(35), TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrWhiteSpace(responseLine));
        return responseLine;
    }

    /// <summary>Asynchronously waits up to 10 seconds for the Engine to exit.</summary>
    /// <returns>A task that represents the wait.</returns>
    public Task WaitForExitAsync() =>
        this._process.WaitForExitAsync(TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    /// <summary>Asynchronously sends one protocol request and reads its response.</summary>
    /// <param name="action">The protocol action.</param>
    /// <param name="requestId">The request correlation identifier.</param>
    /// <param name="parametersJson">The serialized parameters object.</param>
    /// <returns>The parsed Engine response.</returns>
    public Task<JsonDocument> SendAsync(string action, string requestId, string parametersJson) =>
        this.SendAsync(action, requestId, parametersJson, TimeSpan.FromSeconds(35));

    /// <summary>Asynchronously records a repository through the real Engine before analysis acceptance.</summary>
    /// <param name="path">The repository path.</param>
    /// <returns>A task that represents the protocol exchange.</returns>
    public async Task OpenRepositoryAsync(string path)
    {
        var requestId = "analysis-fixture-open-" + Guid.NewGuid().ToString("N");
        using var response = await this.SendAsync(
            "repositories.open",
            requestId,
            JsonSerializer.Serialize(new { path }));
        ProtocolResponseAssertions.AssertResultEnvelope(response, requestId);
    }

    /// <summary>Asynchronously prepares a comparison through the real Engine and returns its freshness token.</summary>
    /// <param name="path">The repository path.</param>
    /// <param name="target">The comparison target.</param>
    /// <param name="source">The optional analyzed source reference.</param>
    /// <returns>The current freshness token.</returns>
    public async Task<string> PrepareFreshnessTokenAsync(string path, string target, string? source = null)
    {
        var requestId = "analysis-fixture-prepare-" + Guid.NewGuid().ToString("N");
        var parameters = source is null
            ? JsonSerializer.Serialize(new { path, target })
            : JsonSerializer.Serialize(new { path, target, source });
        using var response = await this.SendAsync(
            "comparisons.prepare",
            requestId,
            parameters);
        var result = ProtocolResponseAssertions.AssertResultEnvelope(response, requestId);

        return result.GetProperty("freshnessToken").GetString()
            ?? throw new XunitException("Comparison preparation returned no freshness token.");
    }

    /// <summary>Asynchronously polls one run until its terminal summary is available.</summary>
    /// <param name="runId">The analysis run identifier.</param>
    /// <param name="timeout">The maximum observation interval.</param>
    /// <returns>The terminal poll response.</returns>
    public async Task<JsonDocument> PollUntilTerminalAsync(string runId, TimeSpan timeout)
    {
        var startedAt = Stopwatch.GetTimestamp();
        string? lastState = null;
        while (Stopwatch.GetElapsedTime(startedAt) < timeout)
        {
            var remaining = timeout - Stopwatch.GetElapsedTime(startedAt);
            if (remaining <= TimeSpan.Zero)
            {
                break;
            }

            var requestId = "analysis-poll-" + Guid.NewGuid().ToString("N");
            JsonDocument response;
            try
            {
                response = await this.SendAsync(
                    "analysis.pollRun",
                    requestId,
                    JsonSerializer.Serialize(new { runId }),
                    remaining);
            }
            catch (TimeoutException)
            {
                break;
            }

            var result = ProtocolResponseAssertions.AssertResultEnvelope(response, requestId);
            ProtocolResponseAssertions.AssertAnalysisRunSummary(result);
            lastState = result.GetProperty("state").GetString();
            if (result.GetProperty("terminal").ValueKind != JsonValueKind.Null)
            {
                return response;
            }

            response.Dispose();
            remaining = timeout - Stopwatch.GetElapsedTime(startedAt);
            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(
                    remaining < TimeSpan.FromMilliseconds(25) ? remaining : TimeSpan.FromMilliseconds(25),
                    TestContext.Current.CancellationToken);
            }
        }

        throw new XunitException($"Analysis run {runId} did not reach terminal state within {timeout}; last state was {lastState ?? "unobserved"}.");
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        try
        {
            this._process.StandardInput.Close();
            await this._process.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            if (!this._process.HasExited)
            {
                this._process.Kill(entireProcessTree: true);
            }

            await this._process.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None);
        }
        finally
        {
            this._process.Dispose();
            this._localStateDirectory.Dispose();
        }
    }

    /// <summary>Starts a real Engine child process that logs at <c>Debug</c> into a caller-owned directory.</summary>
    /// <param name="logDirectory">The directory for Engine logs.</param>
    /// <returns>A task whose result owns the started Engine process.</returns>
    public static Task<ProtocolTestEngine> StartAsync(string logDirectory) => Task.FromResult(Start(logDirectory));

    /// <summary>Starts a real Engine child process isolated from developer configuration.</summary>
    /// <remarks>
    ///     The Engine runs from this test run's build output with the <c>Production</c> environment, its own temporary
    ///     local-state directory, a missing API key file, and no inherited <c>ChangeLens__</c> settings. Without a log
    ///     directory it logs at its default level into the temporary local-state directory.
    /// </remarks>
    /// <param name="logDirectory">The directory for <c>Debug</c> Engine logs, or <see langword="null" /> for the default level.</param>
    /// <param name="redirectStandardError">Whether standard error is redirected for the test to read.</param>
    /// <param name="environment">Extra environment variables applied last, or <see langword="null" />.</param>
    /// <param name="engineArguments">Extra raw Engine arguments appended after the assembly path, or <see langword="null" />.</param>
    /// <returns>The started Engine process owner.</returns>
    public static ProtocolTestEngine Start(
        string? logDirectory = null,
        bool redirectStandardError = false,
        IReadOnlyDictionary<string, string?>? environment = null,
        IReadOnlyList<string>? engineArguments = null)
    {
        var engineDll = Path.Combine(AppContext.BaseDirectory, "ChangeLens.Engine.dll");
        if (!File.Exists(engineDll))
        {
            throw new InvalidOperationException("The built Engine DLL must exist before a protocol test starts.");
        }

        var localStateDirectory = new TemporaryDirectory();
        var startInfo = new ProcessStartInfo("dotnet")
        {
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = redirectStandardError,
            UseShellExecute = false,
        };
        foreach (var name in startInfo.Environment.Keys.Where(name => name.StartsWith("ChangeLens__", StringComparison.Ordinal)).ToArray())
        {
            startInfo.Environment.Remove(name);
        }

        startInfo.Environment["DOTNET_ENVIRONMENT"] = "Production";
        startInfo.Environment["ChangeLens__LocalState__Directory"] = localStateDirectory.DirectoryPath;
        startInfo.Environment["ChangeLens__Analysis__ModelCompletion__ApiKeyFile"] =
            Path.Combine(localStateDirectory.DirectoryPath, "missing-secrets.env");
        startInfo.Environment["ChangeLens__Logging__FileDirectory"] =
            logDirectory ?? Path.Combine(localStateDirectory.DirectoryPath, "logs");
        if (logDirectory is not null)
        {
            startInfo.Environment["Serilog__MinimumLevel__Default"] = "Debug";
        }

        foreach (var (name, value) in environment ?? new Dictionary<string, string?>())
        {
            startInfo.Environment[name] = value;
        }

        startInfo.ArgumentList.Add(engineDll);
        foreach (var argument in engineArguments ?? [])
        {
            startInfo.ArgumentList.Add(argument);
        }

        var process = Process.Start(startInfo) ?? throw new InvalidOperationException("The ChangeLens Engine process did not start.");
        return new ProtocolTestEngine(process, localStateDirectory);
    }

    private async Task<JsonDocument> SendAsync(
        string action,
        string requestId,
        string parametersJson,
        TimeSpan responseTimeout)
    {
        using var parameters = JsonDocument.Parse(parametersJson);
        var request = JsonSerializer.Serialize(
            new
            {
                protocolVersion = 1,
                requestId,
                action,
                parameters = parameters.RootElement,
            });
        await this._process.StandardInput.WriteLineAsync(request);
        var response = await this._process.StandardOutput.ReadLineAsync(TestContext.Current.CancellationToken)
            .AsTask()
            .WaitAsync(responseTimeout, TestContext.Current.CancellationToken);
        if (string.IsNullOrWhiteSpace(response))
        {
            throw new XunitException("The Engine returned no protocol response.");
        }

        return JsonDocument.Parse(response);
    }
}
