namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Represents one normalized symbol reference found in a source file.
/// </summary>
/// <param name="Name">The normalized referenced name. Cannot be <see langword="null" />.</param>
/// <param name="Kind">The reference kind.</param>
/// <param name="ContainerName">The qualifying container name, or <see langword="null" /> when unqualified.</param>
public sealed record SymbolReference(
    string Name,
    SymbolReferenceKind Kind,
    string? ContainerName);
