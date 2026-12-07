namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Defines the kind of a symbol reference found in a source file.
/// </summary>
public enum SymbolReferenceKind
{
    /// <summary>
    ///     A name declared in the file.
    /// </summary>
    Declared,

    /// <summary>
    ///     A name imported by the file.
    /// </summary>
    Imported,

    /// <summary>
    ///     A name called or constructed by the file.
    /// </summary>
    Called,

    /// <summary>
    ///     An identifier mentioned by the file.
    /// </summary>
    Identifier,
}
