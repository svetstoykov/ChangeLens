namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Represents aggregate diagnostics for one related-test discovery.
/// </summary>
/// <param name="ChangedFileCount">The number of supported changed files considered as link targets.</param>
/// <param name="ChangedSymbolCount">The number of distinct changed declarations available for linking.</param>
/// <param name="CandidateFileCount">The number of candidate test files before the candidate cap.</param>
/// <param name="CandidateFilesRead">The number of candidate test files read after the candidate cap.</param>
/// <param name="ConfirmedTestFileCount">The number of candidates with at least one AST-confirmed test declaration.</param>
/// <param name="HelperFileCount">The number of candidates without a test declaration.</param>
/// <param name="LinkedFileCount">The number of linked test files before the published-file cap.</param>
/// <param name="CandidateCapExceeded">Whether the candidate cap omitted one or more candidate files.</param>
/// <param name="SkipReasons">The skipped-file counts by short reason. Cannot be <see langword="null" />.</param>
public sealed record RelatedTestDiagnostics(
    int ChangedFileCount,
    int ChangedSymbolCount,
    int CandidateFileCount,
    int CandidateFilesRead,
    int ConfirmedTestFileCount,
    int HelperFileCount,
    int LinkedFileCount,
    bool CandidateCapExceeded,
    IReadOnlyDictionary<string, int> SkipReasons);
