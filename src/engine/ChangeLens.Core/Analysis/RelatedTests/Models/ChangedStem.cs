namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Represents a changed source path with its normalized filename stems.
/// </summary>
/// <param name="Path">The changed repository-relative path. Cannot be <see langword="null" />.</param>
/// <param name="Language">The recognized language identifier. Cannot be <see langword="null" />.</param>
/// <param name="Stem">The normalized current filename stem. Cannot be <see langword="null" />.</param>
/// <param name="OriginalStem">The normalized previous filename stem for a rename, or <see langword="null" />.</param>
internal sealed record ChangedStem(
    string Path,
    string Language,
    string Stem,
    string? OriginalStem);
