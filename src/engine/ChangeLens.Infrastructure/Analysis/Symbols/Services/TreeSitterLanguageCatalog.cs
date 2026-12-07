using System.Collections.Concurrent;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Infrastructure.Analysis.Symbols.Constants;
using ChangeLens.Infrastructure.Analysis.Symbols.Models;
using TreeSitter;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Services;

/// <summary>
///     Resolves the Tree-sitter grammar and query pack for a supported language and path.
/// </summary>
/// <remarks>
///     This service is registered as a singleton. It caches immutable native language handles and is thread-safe.
/// </remarks>
internal sealed class TreeSitterLanguageCatalog
{
    private static readonly IReadOnlySet<string> NoNodeTypes = new HashSet<string>(StringComparer.Ordinal);

    private static readonly IReadOnlySet<string> CSharpContainers = new HashSet<string>(StringComparer.Ordinal)
    {
        "class_declaration", "struct_declaration", "record_declaration", "interface_declaration", "enum_declaration",
        "namespace_declaration", "file_scoped_namespace_declaration",
    };

    private static readonly IReadOnlySet<string> TypeScriptContainers = new HashSet<string>(StringComparer.Ordinal)
    {
        "class_declaration", "interface_declaration", "internal_module", "enum_declaration",
    };

    private static readonly IReadOnlySet<string> JavaScriptContainers = new HashSet<string>(StringComparer.Ordinal)
    {
        "class_declaration",
    };

    private static readonly IReadOnlySet<string> PythonContainers = new HashSet<string>(StringComparer.Ordinal)
    {
        "class_definition",
    };

    private static readonly IReadOnlySet<string> GoContainers = new HashSet<string>(StringComparer.Ordinal)
    {
        "type_spec",
    };

    private static readonly IReadOnlySet<string> RustContainers = new HashSet<string>(StringComparer.Ordinal)
    {
        "impl_item", "trait_item", "struct_item", "enum_item", "mod_item",
    };

    private static readonly IReadOnlySet<string> TypeScriptLocalScopes = new HashSet<string>(StringComparer.Ordinal)
    {
        "function_declaration", "function_expression", "arrow_function", "method_definition", "generator_function",
        "generator_function_declaration", "class_static_block", "statement_block",
    };

    private readonly ConcurrentDictionary<string, Language> _languages = new(StringComparer.Ordinal);

    /// <summary>
    ///     Resolves the grammar for a language identifier and repository-relative path.
    /// </summary>
    /// <param name="languageId">The language-neutral identifier. Cannot be <see langword="null" />.</param>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <returns>The resolved grammar, or <see langword="null" /> when the language is unsupported.</returns>
    internal TreeSitterGrammar? Resolve(string languageId, string path) => languageId switch
    {
        SymbolLanguageIds.CSharp => new TreeSitterGrammar(
            languageId, TreeSitterGrammarConstants.CSharpGrammar, SymbolLanguageIds.CSharp, CSharpContainers, NoNodeTypes),
        SymbolLanguageIds.TypeScript => new TreeSitterGrammar(
            languageId,
            path.EndsWith(".tsx", StringComparison.OrdinalIgnoreCase)
                ? TreeSitterGrammarConstants.TsxGrammar
                : TreeSitterGrammarConstants.TypeScriptGrammar,
            SymbolLanguageIds.TypeScript,
            TypeScriptContainers,
            TypeScriptLocalScopes),
        SymbolLanguageIds.JavaScript => new TreeSitterGrammar(
            languageId,
            TreeSitterGrammarConstants.JavaScriptGrammar,
            SymbolLanguageIds.JavaScript,
            JavaScriptContainers,
            TypeScriptLocalScopes),
        SymbolLanguageIds.Python => new TreeSitterGrammar(
            languageId, TreeSitterGrammarConstants.PythonGrammar, SymbolLanguageIds.Python, PythonContainers, NoNodeTypes),
        SymbolLanguageIds.Go => new TreeSitterGrammar(
            languageId, TreeSitterGrammarConstants.GoGrammar, SymbolLanguageIds.Go, GoContainers, NoNodeTypes),
        SymbolLanguageIds.Rust => new TreeSitterGrammar(
            languageId, TreeSitterGrammarConstants.RustGrammar, SymbolLanguageIds.Rust, RustContainers, NoNodeTypes),
        _ => null,
    };

    /// <summary>
    ///     Returns the cached native language handle for a grammar.
    /// </summary>
    /// <param name="grammar">The resolved grammar. Cannot be <see langword="null" />.</param>
    /// <returns>The native language handle.</returns>
    internal Language GetLanguage(TreeSitterGrammar grammar) =>
        this._languages.GetOrAdd(grammar.GrammarName, static name => new Language(name));
}
