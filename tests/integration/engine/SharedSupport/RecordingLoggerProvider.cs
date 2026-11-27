using Microsoft.Extensions.Logging;

namespace ChangeLens.IntegrationTests.Support;

/// <summary>
///     Provides one shared <see cref="RecordingLogger{T}" /> for every category registered through logging builders.
/// </summary>
internal sealed class RecordingLoggerProvider : ILoggerProvider
{
    private readonly RecordingLogger<RecordingLoggerProvider> _logger = new();

    /// <summary>
    ///     Gets a snapshot of the entries captured across all categories.
    /// </summary>
    internal IReadOnlyList<RecordedLogEntry> Entries => this._logger.Entries;

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => this._logger;

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
