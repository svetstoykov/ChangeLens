using System.Diagnostics;
using ChangeLens.Core.Analysis.ChangeAnatomy.Helpers;
using ChangeLens.Core.Analysis.ChangeAnatomy.Interfaces;
using ChangeLens.Core.Analysis.Correspondence.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Engine.Analysis.Pipeline.Helpers;
using ChangeLens.Engine.Analysis.Pipeline.Interfaces;
using ChangeLens.Engine.Analysis.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Engine.Analysis.Pipeline.Services;

/// <summary>
///     Executes the deterministic evidence-collection stage to analyze change anatomy, extract changed-file symbols, and
///     rank correspondence.
/// </summary>
/// <remarks>
///     Registered as a scoped service. The implementation may depend on services registered with any lifetime and does
///     not need to be thread-safe.
/// </remarks>
/// <param name="store">The durable analysis run store. Cannot be <see langword="null" />.</param>
/// <param name="anatomyService">The change-anatomy analysis service. Cannot be <see langword="null" />.</param>
/// <param name="symbolIndexService">The enclosing-symbol lookup service. Cannot be <see langword="null" />.</param>
/// <param name="rankingService">The correspondence-ranking service. Cannot be <see langword="null" />.</param>
/// <param name="logger">The collection step logger. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisCollectEvidenceStep(
    IAnalysisRunStore store,
    IChangeAnatomyService anatomyService,
    ISymbolIndexService symbolIndexService,
    ICorrespondenceRankingService rankingService,
    ILogger<AnalysisCollectEvidenceStep> logger) : IAnalysisCollectEvidenceStep
{
    /// <inheritdoc />
    public async Task<AnalysisStepResult<CollectEvidenceStepOutput>> ExecuteAsync(
        Guid runId, UnderstandRepositoryStepOutput repositoryOutput, CancellationToken userCancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var detail = repositoryOutput.Detail;
        var capture = repositoryOutput.Capture;
        var manifest = capture.Manifest;
        var canonicalPath = detail.Repository.CanonicalPath;

        var anatomyResult = await anatomyService.AnalyzeAsync(canonicalPath, manifest, userCancellationToken);
        if (anatomyResult.IsFailure)
        {
            return AnalysisStepResult<CollectEvidenceStepOutput>.Failed(
                AnalysisStepId.CollectEvidence, anatomyResult.Errors);
        }

        var anatomy = anatomyResult.Data!;
        var rankingResult = await rankingService.RankAsync(canonicalPath, manifest, anatomy, userCancellationToken);
        if (rankingResult.IsFailure)
        {
            return AnalysisStepResult<CollectEvidenceStepOutput>.Failed(
                AnalysisStepId.CollectEvidence, rankingResult.Errors);
        }

        var ranking = rankingResult.Data!;
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.RecordCorrespondenceCandidateCountAsync(runId, ranking.Candidates.Count, CancellationToken.None),
            "record the correspondence candidate count");

        var symbols = await this.ExtractChangedSymbolsAsync(canonicalPath, manifest, userCancellationToken);
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.RecordChangedSymbolsAsync(runId, symbols.Count, symbols.Detail, CancellationToken.None),
            "record the changed-symbol summary");

        logger.LogInformation(
            "Analysis run {RunId} parsed {SymbolCount} changed declaration(s), {CandidateCount} correspondence candidate(s), "
            + "and the change anatomy in {ElapsedMilliseconds:0.000} ms.",
            runId, symbols.Count, ranking.Candidates.Count, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        return AnalysisStepResult<CollectEvidenceStepOutput>.Completed(
            new AnalysisRunStepOutcome(AnalysisStepId.CollectEvidence, AnalysisRunStepState.Succeeded, null),
            new CollectEvidenceStepOutput(detail, capture, repositoryOutput.Profile, anatomy, ranking, symbols));
    }

    private async Task<ChangedSymbolSummary> ExtractChangedSymbolsAsync(
        string canonicalPath, SnapshotManifest manifest, CancellationToken cancellationToken)
    {
        var declarationCount = 0;
        var fileCount = 0;
        var languages = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var entry in manifest.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var language = SymbolLanguageRules.LanguageForPath(entry.Path);
            if (language is null
                || ChangeAnatomyPathRules.ExclusionReason(entry.Path) is not null
                || (entry.OriginalPath is not null && ChangeAnatomyPathRules.ExclusionReason(entry.OriginalPath) is not null))
            {
                continue;
            }

            var side = IsAbsent(entry.HeadObjectId) ? SymbolSide.Before : SymbolSide.After;
            var lookupResult = await symbolIndexService.FindEnclosingAsync(
                canonicalPath, manifest, new SymbolCitation(entry.Path, side, 1, null), cancellationToken);
            if (lookupResult.IsFailure)
            {
                continue;
            }

            var diagnostics = lookupResult.Data!.Diagnostics;
            if (diagnostics.SkipReason is not null)
            {
                continue;
            }

            declarationCount += diagnostics.DeclarationsParsed;
            fileCount++;
            languages.Add(language);
        }

        var detail = fileCount == 0
            ? "0 supported files"
            : $"{fileCount} {(fileCount == 1 ? "file" : "files")} ({string.Join(", ", languages)})";
        return new ChangedSymbolSummary(declarationCount, detail);
    }

    private static bool IsAbsent(string objectId) =>
        string.IsNullOrWhiteSpace(objectId) || objectId.All(static character => character == '0');
}
