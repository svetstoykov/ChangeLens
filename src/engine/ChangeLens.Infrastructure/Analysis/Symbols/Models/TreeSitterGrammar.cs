namespace ChangeLens.Infrastructure.Analysis.Symbols.Models;

/// <summary>
///     Represents one resolved Tree-sitter grammar and its query pack.
/// </summary>
/// <param name="LanguageId">The language-neutral identifier. Cannot be <see langword="null" />.</param>
/// <param name="GrammarName">The Tree-sitter grammar name. Cannot be <see langword="null" />.</param>
/// <param name="QueryPackName">The embedded query pack resource name. Cannot be <see langword="null" />.</param>
/// <param name="ContainerNodeTypes">The grammar node types that introduce a symbol container. Cannot be <see langword="null" />.</param>
/// <param name="LocalScopeNodeTypes">The grammar node types whose descendants are local declarations. Cannot be <see langword="null" />.</param>
internal sealed record TreeSitterGrammar(
    string LanguageId,
    string GrammarName,
    string QueryPackName,
    IReadOnlySet<string> ContainerNodeTypes,
    IReadOnlySet<string> LocalScopeNodeTypes);
