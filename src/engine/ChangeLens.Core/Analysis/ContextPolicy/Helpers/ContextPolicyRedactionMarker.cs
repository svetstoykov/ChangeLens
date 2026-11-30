namespace ChangeLens.Core.Analysis.ContextPolicy.Helpers;

/// <summary>
///     Provides the text that replaces a line withheld by secret redaction.
/// </summary>
public static class ContextPolicyRedactionMarker
{
    /// <summary>
    ///     Creates the replacement text for one redacted line.
    /// </summary>
    /// <param name="patternName">The name of the secret pattern that matched the line. Cannot be <see langword="null" />.</param>
    /// <returns>The marker that replaces the redacted line.</returns>
    public static string Format(string patternName)
    {
        ArgumentNullException.ThrowIfNull(patternName);
        return $"«redacted: {patternName}»";
    }
}
