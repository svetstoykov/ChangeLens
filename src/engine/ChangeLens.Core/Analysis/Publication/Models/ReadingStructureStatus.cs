namespace ChangeLens.Core.Analysis.Publication.Models;

/// <summary>
///     Defines the language-coverage status of the published structural evidence.
/// </summary>
public enum ReadingStructureStatus
{
    /// <summary>Every changed file is in a supported language.</summary>
    Analyzed,

    /// <summary>Some changed files are in a supported language and some are not.</summary>
    PartialLanguages,

    /// <summary>No changed file is in a supported language.</summary>
    NoSupportedLanguages,

    /// <summary>The model was stored before structural evidence existed and was upgraded without it.</summary>
    NotAnalyzed,
}
