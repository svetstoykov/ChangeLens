namespace ChangeLens.Core.Analysis.Symbols.Constants;

/// <summary>
///     Provides the fixed safety bounds for symbol extraction.
/// </summary>
public static class SymbolLimits
{
    /// <summary>Defines the largest source byte count parsed as text.</summary>
    public const int MaximumSourceBytes = 64_000;

    /// <summary>Defines the maximum number of symbols retained for one file.</summary>
    public const int MaximumSymbolsPerFile = 2_000;

    /// <summary>Defines the maximum number of references retained for one file.</summary>
    public const int MaximumReferencesPerFile = 2_000;

    /// <summary>Defines the maximum number of test declarations retained for one file.</summary>
    public const int MaximumTestDeclarationsPerFile = 1_000;

    internal const int ParseTimeoutMilliseconds = 500;

    /// <summary>Defines the time allowed for one file parse.</summary>
    public static readonly TimeSpan ParseTimeout = TimeSpan.FromMilliseconds(ParseTimeoutMilliseconds);
}
