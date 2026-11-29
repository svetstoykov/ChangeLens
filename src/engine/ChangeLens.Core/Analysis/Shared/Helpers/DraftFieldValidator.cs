namespace ChangeLens.Core.Analysis.Shared.Helpers;

/// <summary>
///     Validates identifier and text fields shared by curator and reviewer draft validation.
/// </summary>
internal static class DraftFieldValidator
{
    /// <summary>
    ///     The maximum draft identifier length in characters.
    /// </summary>
    internal const int MaximumIdCharacters = 120;

    /// <summary>
    ///     Determines whether a value is a nonblank identifier of letters, digits, <c>-</c>, <c>_</c>, and <c>.</c>
    ///     within <see cref="MaximumIdCharacters" />.
    /// </summary>
    /// <param name="value">The candidate identifier.</param>
    /// <returns><see langword="true" /> when the identifier is well formed.</returns>
    internal static bool ValidIdentifier(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= MaximumIdCharacters
        && value.All(character => char.IsLetterOrDigit(character) || character is '-' or '_' or '.');

    /// <summary>
    ///     Determines whether a value is nonblank text within a character bound.
    /// </summary>
    /// <param name="value">The candidate text.</param>
    /// <param name="maximumCharacters">The inclusive maximum length in characters.</param>
    /// <returns><see langword="true" /> when the text is nonblank and bounded.</returns>
    internal static bool ValidText(string? value, int maximumCharacters) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maximumCharacters;
}
