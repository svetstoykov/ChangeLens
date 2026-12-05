namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Defines the language-neutral kind of a declared symbol.
/// </summary>
public enum SymbolKind
{
    /// <summary>
    ///     A class, struct, record, enum, or other concrete type.
    /// </summary>
    Type,

    /// <summary>
    ///     An interface or trait declaration.
    /// </summary>
    Interface,

    /// <summary>
    ///     A method declared on a type.
    /// </summary>
    Method,

    /// <summary>
    ///     A free function or module-level function.
    /// </summary>
    Function,

    /// <summary>
    ///     A property declared on a type.
    /// </summary>
    Property,

    /// <summary>
    ///     A field declared on a type.
    /// </summary>
    Field,

    /// <summary>
    ///     A namespace or module declaration.
    /// </summary>
    Module,

    /// <summary>
    ///     A constant declaration.
    /// </summary>
    Constant,
}
