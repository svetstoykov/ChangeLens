using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.Symbols.Interfaces;

/// <summary>
///     Defines language-aware extraction of declarations, test declarations, and references from source text.
/// </summary>
/// <remarks>
///     Implementations are registered as singleton services. They are thread-safe and isolate native parsing behind a
///     per-file time limit.
/// </remarks>
public interface ISymbolExtractor
{
    /// <summary>
    ///     Asynchronously parses one source file and returns its clean structure.
    /// </summary>
    /// <param name="language">The supported language identifier. Cannot be <see langword="null" />.</param>
    /// <param name="path">The repository-relative path used to select a grammar. Cannot be <see langword="null" />.</param>
    /// <param name="sourceText">The source text to parse. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while parsing.</param>
    /// <returns>
    ///     A task whose result contains the extracted structure, or a file-level skip failure for an unsupported
    ///     language, oversized source, parse error, or timeout.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="language" />, <paramref name="path" />, or <paramref name="sourceText" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <exception cref="OperationCanceledException">The <paramref name="cancellationToken" /> is canceled.</exception>
    Task<Result<SymbolExtractionResult>> ExtractAsync(
        string language,
        string path,
        string sourceText,
        CancellationToken cancellationToken);
}
