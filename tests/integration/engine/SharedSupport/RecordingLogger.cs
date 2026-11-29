using Microsoft.Extensions.Logging;

namespace ChangeLens.IntegrationTests.Support;

/// <summary>
///     Captures every log entry at every level so tests can assert on levels, messages, and exceptions.
/// </summary>
/// <remarks>
///     Safe to use from concurrent writers; each read returns a snapshot.
/// </remarks>
/// <typeparam name="T">The logger category type.</typeparam>
internal sealed class RecordingLogger<T> : ILogger<T>
{
    private readonly List<RecordedLogEntry> _entries = [];
    private readonly Lock _sync = new();

    /// <summary>
    ///     Gets a snapshot of the captured entries in logging order.
    /// </summary>
    internal IReadOnlyList<RecordedLogEntry> Entries
    {
        get
        {
            lock (this._sync)
            {
                return [.. this._entries];
            }
        }
    }

    /// <summary>
    ///     Gets a snapshot of the captured entry levels in logging order.
    /// </summary>
    internal IReadOnlyList<LogLevel> Levels => this.Entries.Select(entry => entry.Level).ToArray();

    /// <summary>
    ///     Gets a snapshot of the captured entry exceptions in logging order.
    /// </summary>
    internal IReadOnlyList<Exception?> Exceptions => this.Entries.Select(entry => entry.Exception).ToArray();

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (this._sync)
        {
            this._entries.Add(new RecordedLogEntry(logLevel, formatter(state, exception), exception));
        }
    }
}
