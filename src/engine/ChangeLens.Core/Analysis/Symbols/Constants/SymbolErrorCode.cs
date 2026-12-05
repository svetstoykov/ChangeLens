namespace ChangeLens.Core.Analysis.Symbols.Constants;

/// <summary>
///     Provides the stable error codes produced by symbol extraction.
/// </summary>
public static class SymbolErrorCode
{
    /// <summary>Defines the code for a path whose language is not supported.</summary>
    public const string UnsupportedLanguage = "symbols.unsupported_language";

    /// <summary>Defines the code for a source file that could not be parsed.</summary>
    public const string ParseFailed = "symbols.parse_failed";

    /// <summary>Defines the code for a source file whose parse exceeded its allowed time.</summary>
    public const string ParseTimedOut = "symbols.parse_timed_out";

    /// <summary>Defines the code for a source file larger than the parse bound.</summary>
    public const string SourceTooLarge = "symbols.source_too_large";

    /// <summary>Defines the code for a citation whose line is not valid.</summary>
    public const string InvalidCitation = "symbols.invalid_citation";
}
