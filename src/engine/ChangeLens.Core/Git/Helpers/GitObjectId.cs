using System.Buffers;

namespace ChangeLens.Core.Git.Helpers;

/// <summary>
///     Validates the textual form of a Git object identifier.
/// </summary>
internal static class GitObjectId
{
    private static readonly SearchValues<char> LowercaseHex = SearchValues.Create("0123456789abcdef");

    /// <summary>
    ///     Determines whether a value is a full lowercase SHA-1 or SHA-256 object identifier.
    /// </summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>
    ///     <see langword="true" /> for a 40- or 64-character lowercase hexadecimal value; otherwise,
    ///     <see langword="false" />.
    /// </returns>
    internal static bool IsSupported(ReadOnlySpan<char> value) =>
        value.Length is 40 or 64 &&
        !value.ContainsAnyExcept(LowercaseHex);
}
