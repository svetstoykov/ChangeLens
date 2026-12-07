namespace ChangeLens.Infrastructure.Analysis.Symbols.Constants;

/// <summary>
///     Provides the Tree-sitter grammar names and node-type tables used by symbol extraction.
/// </summary>
internal static class TreeSitterGrammarConstants
{
    /// <summary>Defines the Tree-sitter grammar name for C#.</summary>
    internal const string CSharpGrammar = "C-Sharp";

    /// <summary>Defines the Tree-sitter grammar name for TypeScript.</summary>
    internal const string TypeScriptGrammar = "TypeScript";

    /// <summary>Defines the Tree-sitter grammar name for TSX.</summary>
    internal const string TsxGrammar = "TSX";

    /// <summary>Defines the Tree-sitter grammar name for JavaScript.</summary>
    internal const string JavaScriptGrammar = "JavaScript";

    /// <summary>Defines the Tree-sitter grammar name for Python.</summary>
    internal const string PythonGrammar = "Python";

    /// <summary>Defines the Tree-sitter grammar name for Go.</summary>
    internal const string GoGrammar = "Go";

    /// <summary>Defines the Tree-sitter grammar name for Rust.</summary>
    internal const string RustGrammar = "Rust";

    /// <summary>Defines the embedded query pack folder suffix.</summary>
    internal const string QueryPackResourceSuffix = ".Queries.";

    /// <summary>Defines the embedded query pack file extension.</summary>
    internal const string QueryPackFileExtension = ".scm";
}
