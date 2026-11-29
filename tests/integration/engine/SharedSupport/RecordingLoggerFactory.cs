using Microsoft.Extensions.Logging;

namespace ChangeLens.IntegrationTests.Support;

/// <summary>
///     Hands one caller-supplied logger to every category for services that take an <see cref="ILoggerFactory" />.
/// </summary>
/// <param name="logger">The logger returned for every category. Cannot be <see langword="null" />.</param>
internal sealed class RecordingLoggerFactory(ILogger logger) : ILoggerFactory
{
    private readonly ILogger _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => this._logger;

    /// <inheritdoc />
    public void AddProvider(ILoggerProvider provider) => ArgumentNullException.ThrowIfNull(provider);

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
