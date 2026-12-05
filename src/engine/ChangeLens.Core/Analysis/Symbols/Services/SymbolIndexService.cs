using ChangeLens.Core.Analysis.Snapshots.Helpers;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Analysis.Symbols.Services;

/// <summary>
///     Resolves the innermost clean declaration that encloses a citation on its captured side.
/// </summary>
/// <remarks>
///     <para>
///         The Engine registers this service as scoped. It serves one analysis request and does not need to be
///         thread-safe.
///     </para>
///     <para>
///         The service reads only the frozen blob named by the manifest entry for the citation path. It never reads the
///         worktree and never guesses when the language is unsupported or the focus line is inside a syntax error.
///     </para>
/// </remarks>
/// <param name="readerFactory">The factory that opens the frozen-tree reader for the snapshot. Cannot be <see langword="null" />.</param>
/// <param name="extractor">The language-aware symbol extractor. Cannot be <see langword="null" />.</param>
/// <param name="logger">The logger for lookup outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="readerFactory" />, <paramref name="extractor" />, or <paramref name="logger" /> is
///     <see langword="null" />.
/// </exception>
public sealed class SymbolIndexService(
    IFrozenGitTreeReaderFactory readerFactory,
    ISymbolExtractor extractor,
    ILogger<SymbolIndexService> logger) : ISymbolIndexService
{
    private readonly IFrozenGitTreeReaderFactory _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
    private readonly ISymbolExtractor _extractor = extractor ?? throw new ArgumentNullException(nameof(extractor));
    private readonly ILogger<SymbolIndexService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<EnclosingSymbolResult>> FindEnclosingAsync(
        string canonicalPath,
        SnapshotManifest snapshot,
        SymbolCitation citation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(canonicalPath);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(citation);
        if (citation.StartLine < 1)
        {
            return Result.Fail<EnclosingSymbolResult>(OperationError.Validation(
                "The citation start line must be at least 1.", SymbolErrorCode.InvalidCitation));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var language = SymbolLanguageRules.LanguageForPath(citation.Path);
        if (language is null)
        {
            return Result.Success(Skipped(citation.Path, null, "unsupported language"));
        }

        var entry = snapshot.Entries.FirstOrDefault(candidate => candidate.Path.Equals(citation.Path, StringComparison.Ordinal))
            ?? (citation.Side == SymbolSide.Before
                ? snapshot.Entries.FirstOrDefault(candidate =>
                    candidate.OriginalPath?.Equals(citation.Path, StringComparison.Ordinal) == true)
                : null);
        if (entry is null)
        {
            return Result.Success(Skipped(citation.Path, language, "citation path is not part of the snapshot"));
        }

        var objectId = citation.Side == SymbolSide.Before ? entry.MergeBaseObjectId : entry.HeadObjectId;
        if (IsAbsent(objectId))
        {
            return Result.Success(Skipped(citation.Path, language, "captured blob is absent on the cited side"));
        }

        var readerResult = this._readerFactory.Open(canonicalPath, snapshot);
        if (readerResult.IsFailure)
        {
            return Result.ErrorFromResult<EnclosingSymbolResult>(readerResult);
        }

        var blobResult = await readerResult.Data!.ReadBlobAsync(objectId, cancellationToken);
        if (blobResult.IsFailure)
        {
            return Result.ErrorFromResult<EnclosingSymbolResult>(blobResult);
        }

        var blob = blobResult.Data!;
        if (!blob.HasText)
        {
            return Result.Success(Skipped(citation.Path, language, FrozenGitBlobSkipDescriptions.Describe(blob.SkipReason)));
        }

        var sourceText = string.Join('\n', blob.Lines);
        var extractionResult = await this._extractor.ExtractAsync(language, citation.Path, sourceText, cancellationToken);
        if (extractionResult.IsFailure)
        {
            var code = extractionResult.Errors.Count > 0 ? extractionResult.Errors[0].Code : null;
            this._logger.LogDebug(
                "Enclosing-symbol lookup skipped {FilePath} with error code {ErrorCode}.", citation.Path, code);
            return Result.Success(Skipped(citation.Path, language, code ?? "source could not be parsed"));
        }

        var extraction = extractionResult.Data!;
        var focusLine = citation.FocusLine is > 0 ? citation.FocusLine.Value : citation.StartLine;
        if (extraction.Diagnostics.SyntaxErrorSpans.Any(span => span.Contains(focusLine)))
        {
            return Result.Success(Created(
                citation.Path, language, extraction, null, "focus line is inside a syntax-error span"));
        }

        var symbol = extraction.VerifiedSymbols
            .Where(candidate => candidate.StartLine <= focusLine && focusLine <= candidate.EndLine)
            .OrderBy(candidate => candidate.EndLine - candidate.StartLine)
            .ThenByDescending(candidate => candidate.StartLine)
            .ThenBy(candidate => candidate.Name, StringComparer.Ordinal)
            .FirstOrDefault();
        return Result.Success(Created(citation.Path, language, extraction, symbol, null));
    }

    private static bool IsAbsent(string objectId) =>
        string.IsNullOrWhiteSpace(objectId) || objectId.All(static character => character == '0');

    private static EnclosingSymbolResult Skipped(string path, string? language, string reason) => Created(
        path, language, null, null, reason);

    private static EnclosingSymbolResult Created(
        string path,
        string? language,
        SymbolExtractionResult? extraction,
        DeclaredSymbol? symbol,
        string? skipReason)
    {
        var summary = language is null ? $"unsupported: {path}" : $"{language}: {path}";
        var diagnostics = new SymbolIndexDiagnostics(
            extraction?.Symbols.Count ?? 0,
            extraction?.VerifiedSymbols.Count ?? 0,
            summary,
            skipReason);
        return new EnclosingSymbolResult(symbol, language, diagnostics);
    }
}
