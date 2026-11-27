using System.Buffers;
using System.Text;

namespace ChangeLens.Core.Git.Helpers;

/// <summary>
///     Counts Unicode scalars in UTF-16 text supplied across the engine boundary.
/// </summary>
internal static class UnicodeScalars
{
    /// <summary>
    ///     Determines whether a value is well-formed UTF-16 with at most a maximum number of Unicode scalars.
    /// </summary>
    /// <param name="value">The value to inspect.</param>
    /// <param name="maximum">The inclusive maximum number of Unicode scalars.</param>
    /// <returns><see langword="true" /> when the value is valid and within the bound.</returns>
    internal static bool HasAtMost(ReadOnlySpan<char> value, int maximum)
    {
        var remaining = value;
        var count = 0;
        while (!remaining.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(remaining, out _, out var charactersConsumed);
            if (status != OperationStatus.Done || ++count > maximum)
            {
                return false;
            }

            remaining = remaining[charactersConsumed..];
        }

        return true;
    }
}
