using System.Text;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.Analysis.Symbols.Helpers;
using ChangeLens.Infrastructure.Analysis.Symbols.Models;
using Microsoft.Extensions.Logging;
using TreeSitter;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Services;

/// <summary>
///     Extracts declarations, test declarations, and references from source files and manifests.
/// </summary>
/// <remarks>
///     <para>
///         The Engine registers this service as a singleton. It is thread-safe: native language handles and compiled
///         queries are immutable and cached, while every parse uses its own parser, tree, and query cursor.
///     </para>
///     <para>
///         Each parse runs on an isolated background thread with a fixed time limit. A timeout, parser failure, or
///         native error is a file-level skip that never fails the run.
///     </para>
/// </remarks>
public sealed class TreeSitterSymbolExtractor : ISymbolExtractor
{
    private readonly TreeSitterLanguageCatalog _catalog;
    private readonly TreeSitterQueryPackProvider _queryPacks;
    private readonly ILogger<TreeSitterSymbolExtractor> _logger;
    private readonly TimeSpan _parseTimeout;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TreeSitterSymbolExtractor" /> class.
    /// </summary>
    /// <param name="catalog">The grammar catalog. Cannot be <see langword="null" />.</param>
    /// <param name="queryPacks">The embedded query pack provider. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The logger for file-level skips. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="catalog" />, <paramref name="queryPacks" />, or <paramref name="logger" /> is
    ///     <see langword="null" />.
    /// </exception>
    internal TreeSitterSymbolExtractor(
        TreeSitterLanguageCatalog catalog,
        TreeSitterQueryPackProvider queryPacks,
        ILogger<TreeSitterSymbolExtractor> logger)
        : this(catalog, queryPacks, logger, SymbolLimits.ParseTimeout)
    {
    }

    /// <summary>
    ///     Initializes a new instance with an explicit parse timeout for controlled tests.
    /// </summary>
    /// <param name="catalog">The grammar catalog. Cannot be <see langword="null" />.</param>
    /// <param name="queryPacks">The embedded query pack provider. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The logger for file-level skips. Cannot be <see langword="null" />.</param>
    /// <param name="parseTimeout">The time allowed for one parse.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="catalog" />, <paramref name="queryPacks" />, or <paramref name="logger" /> is
    ///     <see langword="null" />.
    /// </exception>
    internal TreeSitterSymbolExtractor(
        TreeSitterLanguageCatalog catalog,
        TreeSitterQueryPackProvider queryPacks,
        ILogger<TreeSitterSymbolExtractor> logger,
        TimeSpan parseTimeout)
    {
        this._catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        this._queryPacks = queryPacks ?? throw new ArgumentNullException(nameof(queryPacks));
        this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this._parseTimeout = parseTimeout;
    }

    /// <inheritdoc />
    public Task<Result<SymbolExtractionResult>> ExtractAsync(
        string language,
        string path,
        string sourceText,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(sourceText);
        cancellationToken.ThrowIfCancellationRequested();
        if (Encoding.UTF8.GetByteCount(sourceText) > SymbolLimits.MaximumSourceBytes)
        {
            return Task.FromResult(Result.Fail<SymbolExtractionResult>(OperationError.UnprocessableInput(
                "The source file exceeds the symbol extraction size bound.", SymbolErrorCode.SourceTooLarge)));
        }

        if (SymbolLanguageRules.IsManifest(language))
        {
            var manifest = ManifestSymbolReader.Read(language, path, sourceText, this._parseTimeout, cancellationToken);
            if (manifest.IsFailure && manifest.Errors[0].Code != SymbolErrorCode.UnsupportedLanguage)
            {
                this._logger.LogDebug(
                    "Symbol extraction skipped manifest {FilePath} with error code {ErrorCode}.", path, manifest.Errors[0].Code);
            }

            return Task.FromResult(manifest);
        }

        var grammar = this._catalog.Resolve(language, path);
        if (grammar is null)
        {
            return Task.FromResult(Result.Fail<SymbolExtractionResult>(OperationError.Validation(
                "The source language is not supported for symbol extraction.", SymbolErrorCode.UnsupportedLanguage)));
        }

        Language nativeLanguage;
        Query query;
        try
        {
            nativeLanguage = this._catalog.GetLanguage(grammar);
            query = this._queryPacks.GetQuery(grammar, nativeLanguage);
        }
        catch (Exception exception)
        {
            this._logger.LogWarning(
                "Symbol extraction could not load the {Language} grammar with error code {ErrorCode}.",
                language, SymbolErrorCode.ParseFailed);
            this._logger.LogDebug(exception, "Symbol extraction could not load the grammar for file {FilePath}.", path);
            return Task.FromResult(Result.Fail<SymbolExtractionResult>(OperationError.ExternalDependencyFailure(
                "The source grammar could not be loaded.", SymbolErrorCode.ParseFailed)));
        }

        var result = TreeSitterParseGuard.Run(
            () => Parse(nativeLanguage, query, grammar, path, sourceText), this._parseTimeout);
        if (result.IsFailure)
        {
            var code = result.Errors.Count > 0 ? result.Errors[0].Code : null;
            this._logger.LogWarning(
                "Symbol extraction skipped a file for language {Language} with error code {ErrorCode}.", language, code);
            this._logger.LogDebug(
                "Symbol extraction skipped file {FilePath} for language {Language} with error code {ErrorCode}.",
                path, language, code);
        }

        return Task.FromResult(result);
    }

    private static SymbolExtractionResult Parse(
        Language nativeLanguage,
        Query query,
        TreeSitterGrammar grammar,
        string path,
        string sourceText)
    {
        var (text, batsNames) = TreeSitterSourcePreparation.Prepare(grammar.LanguageId, path, sourceText);
        using var parser = new Parser(nativeLanguage);
        using var tree = parser.Parse(text)
            ?? throw new InvalidOperationException("The Tree-sitter parser returned no syntax tree.");
        using var cursor = new QueryCursor();
        cursor.Execute(query, tree.RootNode);
        return TreeSitterSymbolMapper.Map(tree.RootNode, cursor.Matches, grammar, path, batsNames);
    }
}
