namespace ChangeLens.Infrastructure.Analysis.Symbols.Constants;

/// <summary>
///     Provides the Tree-sitter grammar names and node-type tables used by symbol extraction.
/// </summary>
internal static class TreeSitterGrammarConstants
{
    internal const string KotlinGrammar = "kotlin";
    internal const string FSharpGrammar = "fsharp";
    internal const string PowerShellGrammar = "powershell";
    internal const string DockerfileGrammar = "dockerfile";
    internal const string ProtobufGrammar = "proto";
    internal const string GraphQLGrammar = "graphql";

    internal const string MacArmRuntime = "osx-arm64";
    internal const string WindowsX64Runtime = "win-x64";
    internal const string PowerShellImportCommand = "Import-Module";
    internal const string PowerShellNameParameter = "-Name";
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

    /// <summary>Defines the Tree-sitter grammar name for Java.</summary>
    internal const string JavaGrammar = "java";

    /// <summary>Defines the Tree-sitter grammar name for C.</summary>
    internal const string CGrammar = "c";

    /// <summary>Defines the Tree-sitter grammar name for C++.</summary>
    internal const string CppGrammar = "cpp";

    /// <summary>Defines the Tree-sitter grammar name for PHP.</summary>
    internal const string PhpGrammar = "php";

    /// <summary>Defines the Tree-sitter grammar name for Ruby.</summary>
    internal const string RubyGrammar = "ruby";

    /// <summary>Defines the Tree-sitter grammar name for Scala.</summary>
    internal const string ScalaGrammar = "scala";

    /// <summary>Defines the Tree-sitter grammar name for Bash.</summary>
    internal const string BashGrammar = "bash";

    /// <summary>Defines the embedded query pack folder suffix.</summary>
    internal const string QueryPackResourceSuffix = ".Queries.";

    /// <summary>Defines the embedded query pack file extension.</summary>
    internal const string QueryPackFileExtension = ".scm";
}
