using System.Text;
using ChangeLens.Core.Git.Models;

namespace ChangeLens.Core.Git.Helpers;

/// <summary>
///     Inspects captured Git command text shared by the comparison, remote-baseline, and snapshot services.
/// </summary>
internal static class GitOutputText
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>
    ///     Determines whether a command exited with a given code without producing either stream.
    /// </summary>
    /// <param name="output">The captured Git output. Cannot be <see langword="null" />.</param>
    /// <param name="exitCode">The expected process exit code.</param>
    /// <returns><see langword="true" /> for the expected exit code and two empty streams.</returns>
    internal static bool IsQuiet(GitCommandOutput output, int exitCode) =>
        output.ExitCode == exitCode && output.StandardOutput.Length == 0 && output.StandardError.Length == 0;

    /// <summary>
    ///     Determines whether text is valid UTF-16 whose strict UTF-8 encoding fits a byte bound.
    /// </summary>
    /// <param name="value">The decoded text. Cannot be <see langword="null" />.</param>
    /// <param name="maximumBytes">The inclusive maximum UTF-8 byte count.</param>
    /// <returns><see langword="true" /> when the text is valid and bounded.</returns>
    internal static bool HasValidUtf8WithinBytes(string value, int maximumBytes)
    {
        try
        {
            return StrictUtf8.GetByteCount(value) <= maximumBytes;
        }
        catch (EncoderFallbackException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Removes one optional LF or CRLF while preserving every other character.
    /// </summary>
    /// <param name="value">The captured text. Cannot be <see langword="null" />.</param>
    /// <returns>The text without one optional terminal line ending.</returns>
    internal static string RemoveOneTerminalLineEnding(string value) =>
        value.EndsWith("\r\n", StringComparison.Ordinal) ? value[..^2] : value.EndsWith('\n') ? value[..^1] : value;

    /// <summary>
    ///     Recognizes the reviewed C-locale diagnostic for an exact revision that does not exist.
    /// </summary>
    /// <param name="output">The captured target-resolution output. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> only for exit code 128, empty standard output, and the exact missing-revision diagnostic.</returns>
    internal static bool IsConfirmedMissingRevision(GitCommandOutput output) =>
        output.ExitCode == 128
        && output.StandardOutput.Length == 0
        && RemoveOneTerminalLineEnding(output.StandardError).Equals("fatal: Needed a single revision", StringComparison.OrdinalIgnoreCase);
}
