using Microsoft.Extensions.Logging;

namespace ChangeLens.IntegrationTests.Support;

/// <summary>
///     Represents one log entry captured by <see cref="RecordingLogger{T}" />.
/// </summary>
/// <param name="Level">The entry level.</param>
/// <param name="Message">The formatted message.</param>
/// <param name="Exception">The logged exception, or <see langword="null" />.</param>
internal sealed record RecordedLogEntry(LogLevel Level, string Message, Exception? Exception);
