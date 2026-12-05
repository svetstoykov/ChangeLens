using System.Collections.Concurrent;
using System.Reflection;
using ChangeLens.Infrastructure.Analysis.Symbols.Constants;
using ChangeLens.Infrastructure.Analysis.Symbols.Models;
using TreeSitter;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Services;

/// <summary>
///     Loads and caches the embedded declarative query packs for every grammar.
/// </summary>
/// <remarks>
///     This service is registered as a singleton. Query packs and compiled queries are immutable and cached for the
///     process lifetime.
/// </remarks>
internal sealed class TreeSitterQueryPackProvider
{
    private readonly Assembly _assembly = typeof(TreeSitterQueryPackProvider).Assembly;
    private readonly ConcurrentDictionary<string, string> _texts = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Query> _queries = new(StringComparer.Ordinal);

    /// <summary>
    ///     Returns the cached compiled query for a grammar and language handle.
    /// </summary>
    /// <param name="grammar">The resolved grammar. Cannot be <see langword="null" />.</param>
    /// <param name="language">The native language handle. Cannot be <see langword="null" />.</param>
    /// <returns>The compiled query pack.</returns>
    internal Query GetQuery(TreeSitterGrammar grammar, Language language)
    {
        var key = $"{grammar.GrammarName}|{grammar.QueryPackName}";
        return this._queries.GetOrAdd(key, _ => new Query(language, this.GetText(grammar.QueryPackName)));
    }

    /// <summary>
    ///     Returns the cached query text for a query pack.
    /// </summary>
    /// <param name="packName">The query pack name without an extension. Cannot be <see langword="null" />.</param>
    /// <returns>The embedded query text.</returns>
    internal string GetText(string packName) => this._texts.GetOrAdd(packName, name =>
    {
        var suffix = $"{TreeSitterGrammarConstants.QueryPackResourceSuffix}{name}{TreeSitterGrammarConstants.QueryPackFileExtension}";
        var resourceName = this._assembly.GetManifestResourceNames()
            .FirstOrDefault(candidate => candidate.EndsWith(suffix, StringComparison.Ordinal));
        if (resourceName is null)
        {
            throw new InvalidOperationException($"The embedded symbol query pack '{name}' was not found.");
        }

        using var stream = this._assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The embedded symbol query pack '{name}' could not be opened.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });
}
