namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Represents one changed declaration that a test file may reference.
/// </summary>
/// <param name="Path">The changed repository-relative path. Cannot be <see langword="null" />.</param>
/// <param name="Name">The declared symbol name. Cannot be <see langword="null" />.</param>
/// <param name="ContainerName">The enclosing container name, or <see langword="null" />.</param>
/// <param name="IsDeletedOnly">Whether the declaration exists only on the before side.</param>
internal sealed record ChangedSymbolTarget(
    string Path,
    string Name,
    string? ContainerName,
    bool IsDeletedOnly);
