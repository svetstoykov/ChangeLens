namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Represents the areas attributed to one linked test file.
/// </summary>
/// <param name="Path">The repository-relative test file path. Cannot be <see langword="null" />.</param>
/// <param name="AreaIds">The overlapping area identifiers in stable order. Cannot be <see langword="null" />.</param>
public sealed record RelatedTestAreaAssignment(
    string Path,
    IReadOnlyList<string> AreaIds);
