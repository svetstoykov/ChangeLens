using System.Diagnostics;
using ChangeLens.Core.Analysis.ChangeAnatomy.Models;
using ChangeLens.Core.Analysis.Publication.Interfaces;
using ChangeLens.Core.Analysis.Publication.Models;
using ChangeLens.Core.Analysis.RelatedTests.Constants;
using ChangeLens.Core.Analysis.RelatedTests.Helpers;
using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.Review.Models;
using ChangeLens.Core.Analysis.Shared.Models;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.Analysis.Pipeline.Helpers;
using ChangeLens.Engine.Analysis.Pipeline.Interfaces;
using ChangeLens.Engine.Analysis.Pipeline.Models;
using ChangeLens.Engine.Analysis.ReadingModel.Constants;
using ChangeLens.Engine.Analysis.ReadingModel.Helpers;
using ChangeLens.Engine.Analysis.ReadingModel.Models;
using ChangeLens.Engine.Protocol.Interfaces;
using Microsoft.Extensions.Logging;
using CoreReadingModel = ChangeLens.Core.Analysis.Publication.Models.ReadingModel;

namespace ChangeLens.Engine.Analysis.Pipeline.Services;

/// <summary>
///     Validates, checks, structures, and publishes the curated reading model, records validation removals, and projects
///     the protocol payload within the poll response budget.
/// </summary>
/// <remarks>
///     Registered as a scoped service. The implementation may depend on services registered with any lifetime and does
///     not need to be thread-safe.
/// </remarks>
/// <param name="store">The durable analysis run store. Cannot be <see langword="null" />.</param>
/// <param name="publicationService">The reading-model publication service. Cannot be <see langword="null" />.</param>
/// <param name="symbolIndexService">The enclosing-symbol lookup service. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The protocol serializer for reading-model documents. Cannot be <see langword="null" />.</param>
/// <param name="logger">The publication step logger. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisPublicationStep(
    IAnalysisRunStore store,
    IPublicationService publicationService,
    ISymbolIndexService symbolIndexService,
    IEngineProtocolSerializer protocolSerializer,
    ILogger<AnalysisPublicationStep> logger) : IAnalysisPublicationStep
{
    /// <inheritdoc />
    public async Task<AnalysisStepResult<AnalysisReadingProjection>> ExecuteAsync(
        Guid runId, ConnectEvidenceStepOutput connection, CurationStepOutput curation, CancellationToken userCancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        ValidationRemoval[] removals = [.. curation.Validation.Removals, .. curation.Review.Removals];
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.RecordValidationRemovalCountAsync(runId, removals.Length, CancellationToken.None),
            "record the validation removal count");

        var publicationRequest = new PublicationRequest(
            curation.Validation, connection.Binder, connection.Graph, connection.Policy, connection.Ranking, curation.Review.Review);
        var publicationResult = await publicationService.PublishAsync(publicationRequest, userCancellationToken);
        if (publicationResult.IsFailure)
        {
            return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                AnalysisStepId.ValidateAndPublish, publicationResult.Errors);
        }

        var publication = publicationResult.Data!;
        var structure = await this.BuildStructureAsync(connection, publication.ReadingModel, userCancellationToken);
        var readingModel = publication.ReadingModel with { Structural = structure };
        var modelResult = ReadingModelProtocolMapper.ToProtocol(readingModel);
        if (modelResult.IsFailure)
        {
            return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                AnalysisStepId.ValidateAndPublish, modelResult.Errors);
        }

        var model = modelResult.Data!;
        var projectionResult = this.Project(model, removals);
        if (projectionResult.IsFailure)
        {
            return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                AnalysisStepId.ValidateAndPublish, projectionResult.Errors);
        }

        var projection = projectionResult.Data!;
        var reviewUnavailable = curation.Review.Review.Status == ReadingReviewStatus.Failed;
        if (!ReadingProjectionBudget.Fits(projection))
        {
            model = model with { Structural = ReadingProjectionBudget.TrimRelatedTests(model.Structural) };
            projection = this.ProjectOrNull(model, removals);
            if (projection is null)
            {
                return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                    AnalysisStepId.ValidateAndPublish, AnalysisFailureCode.ReadingModelTooLarge);
            }
        }

        if (!ReadingProjectionBudget.Fits(projection))
        {
            model = model with { Structural = ReadingProjectionBudget.TrimCitationSymbols(model.Structural) };
            projection = this.ProjectOrNull(model, removals);
            if (projection is null)
            {
                return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                    AnalysisStepId.ValidateAndPublish, AnalysisFailureCode.ReadingModelTooLarge);
            }
        }

        if (!ReadingProjectionBudget.Fits(projection))
        {
            if (curation.Review.Review.Status != ReadingReviewStatus.Ran)
            {
                return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                    AnalysisStepId.ValidateAndPublish, AnalysisFailureCode.ReadingModelTooLarge);
            }

            var fallbackModel = publicationService.Rebuild(
                publication.Explanation, connection.Binder, connection.Graph, PublicationReview.TooLarge);
            var fallbackResult = ReadingModelProtocolMapper.ToProtocol(fallbackModel with { Structural = structure });
            if (fallbackResult.IsFailure)
            {
                return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                    AnalysisStepId.ValidateAndPublish, fallbackResult.Errors);
            }

            projection = this.ProjectOrNull(
                fallbackResult.Data! with { Structural = model.Structural }, curation.Validation.Removals);
            if (projection is null || !ReadingProjectionBudget.Fits(projection))
            {
                return AnalysisStepResult<AnalysisReadingProjection>.Failed(
                    AnalysisStepId.ValidateAndPublish, AnalysisFailureCode.ReadingModelTooLarge);
            }

            logger.LogWarning(
                "Analysis run {RunId} dropped the review's {FindingCount} finding(s) and {RemovalCount} removal record(s) because the "
                + "reading projection exceeded the poll response budget.",
                runId, curation.Review.Review.Findings.Count, curation.Review.Removals.Count);
            reviewUnavailable = true;
        }

        logger.LogInformation(
            "Analysis run {RunId} published a reading model with {RemovalCount} removal(s), {EvidenceCount} evidence node(s), "
            + "{FindingCount} finding(s), {CitationSymbolCount} citation symbol(s), {RelatedTestCount} related test file(s), and "
            + "review status {ReviewStatus} in {ElapsedMilliseconds:0.000} ms.",
            runId, removals.Length, model.Citations.Count, model.Findings.Count, model.Structural.CitationSymbols.Count,
            model.Structural.RelatedTests.Files.Count, curation.Review.Review.Status,
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        var outcome = reviewUnavailable
            ? new AnalysisRunStepOutcome(
                AnalysisStepId.ValidateAndPublish, AnalysisRunStepState.SucceededWithLimitations,
                AnalysisLimitationReason.ReviewUnavailable)
            : new AnalysisRunStepOutcome(AnalysisStepId.ValidateAndPublish, AnalysisRunStepState.Succeeded, null);
        return AnalysisStepResult<AnalysisReadingProjection>.Completed(outcome, projection);
    }

    private async Task<ReadingStructure> BuildStructureAsync(
        ConnectEvidenceStepOutput connection, CoreReadingModel model, CancellationToken cancellationToken)
    {
        var manifest = connection.Capture.Manifest;
        var unsupportedCount = manifest.Entries.Count(entry => SymbolLanguageRules.LanguageForPath(entry.Path) is null);
        var supportedCount = manifest.Entries.Count - unsupportedCount;
        var status = unsupportedCount == 0
            ? ReadingStructureStatus.Analyzed
            : supportedCount == 0
                ? ReadingStructureStatus.NoSupportedLanguages
                : ReadingStructureStatus.PartialLanguages;
        var citationSymbols = await this.ResolveCitationSymbolsAsync(connection, model, cancellationToken);
        var assignments = RelatedTestAreaAttributor.Attribute(BuildAreaCitedPaths(model), connection.RelatedTests.Files);
        var areaIdsByPath = assignments.ToDictionary(assignment => assignment.Path, assignment => assignment.AreaIds, StringComparer.Ordinal);
        var files = connection.RelatedTests.Files
            .Take(ReadingModelProtocolConstants.MaximumRelatedTestFiles)
            .Select(file => new ReadingRelatedTestFile(
                file.Path,
                file.ObjectId,
                file.Language,
                ToTestFramework(file.TestFramework),
                [.. file.LinkKinds.Select(ToLinkKind)],
                file.LinkedChangedPaths,
                [.. file.LinkedSymbols.Select(symbolName => Limit(symbolName, ReadingModelProtocolConstants.MaximumSymbolNameLength))],
                areaIdsByPath.GetValueOrDefault(file.Path) ?? [],
                [.. file.TestCases
                    .Take(RelatedTestConstants.MaximumCasesPerFile)
                    .Select(testCase => new ReadingRelatedTestCase(
                        Limit(testCase.Name, ReadingModelProtocolConstants.MaximumSymbolNameLength), testCase.Line))]))
            .ToArray();
        var truncated = connection.RelatedTests.Truncated
            || files.Length < connection.RelatedTests.Files.Count;
        return new ReadingStructure(
            status,
            unsupportedCount,
            connection.Profile,
            citationSymbols,
            new ReadingRelatedTests(connection.RelatedTests.TotalLinkedFiles, connection.RelatedTests.TotalLinkedCases, truncated, files));
    }

    private async Task<IReadOnlyList<CitationSymbol>> ResolveCitationSymbolsAsync(
        ConnectEvidenceStepOutput connection, CoreReadingModel model, CancellationToken cancellationToken)
    {
        var symbols = new List<CitationSymbol>();
        var seen = new HashSet<(string ClaimId, string NodeId)>();
        foreach (var citation in model.Citations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (symbols.Count >= ReadingModelProtocolConstants.MaximumCitationSymbols
                || !seen.Add((citation.ClaimId, citation.NodeId)))
            {
                continue;
            }

            var focusLine = citation.Focus.Count > 0 ? citation.Focus[0].StartLine : (int?)null;
            var symbolCitation = new SymbolCitation(
                citation.Path, ToSymbolSide(citation.Side), citation.StartLine, focusLine);
            var lookupResult = await symbolIndexService.FindEnclosingAsync(
                connection.Detail.Repository.CanonicalPath, connection.Capture.Manifest, symbolCitation, cancellationToken);
            if (lookupResult.IsFailure || lookupResult.Data!.Symbol is not { } symbol)
            {
                continue;
            }

            symbols.Add(new CitationSymbol(
                citation.ClaimId,
                citation.NodeId,
                Limit(symbol.Name, ReadingModelProtocolConstants.MaximumSymbolNameLength),
                symbol.ContainerName is null
                    ? null
                    : Limit(symbol.ContainerName, ReadingModelProtocolConstants.MaximumSymbolNameLength),
                symbol.Kind,
                symbol.StartLine,
                symbol.EndLine));
        }

        return symbols;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> BuildAreaCitedPaths(CoreReadingModel model)
    {
        var pathsByClaim = model.Citations
            .GroupBy(citation => citation.ClaimId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group.Select(citation => citation.Path).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);
        var pathsByArea = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var area in model.Areas)
        {
            var claimIds = AreaClaimIds(area);
            pathsByArea[area.Id] = claimIds
                .SelectMany(claimId => pathsByClaim.GetValueOrDefault(claimId) ?? [])
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        return pathsByArea;
    }

    private static IEnumerable<string> AreaClaimIds(ReadingArea area)
    {
        if (area.Summary is { } summary)
        {
            yield return summary.ClaimId;
        }

        foreach (var step in area.OrderedSteps)
        {
            yield return step.ClaimId;
        }

        foreach (var purpose in area.Purposes)
        {
            yield return purpose.ClaimId;
        }

        foreach (var relationship in area.Relationships)
        {
            yield return relationship.ClaimId;
        }
    }

    private static SymbolSide ToSymbolSide(ChangeAnatomySide side) =>
        side == ChangeAnatomySide.Before ? SymbolSide.Before : SymbolSide.After;

    private static string Limit(string value, int maximumLength) =>
        value.Length > maximumLength ? value[..maximumLength] : value;

    private static string ToLinkKind(RelatedTestLinkKind kind) => kind switch
    {
        RelatedTestLinkKind.Changed => ReadingModelProtocolConstants.LinkKindChanged,
        RelatedTestLinkKind.SymbolReference => ReadingModelProtocolConstants.LinkKindSymbolReference,
        RelatedTestLinkKind.FilenameMatch => ReadingModelProtocolConstants.LinkKindFilenameMatch,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unapproved related-test link kind."),
    };

    private static string? ToTestFramework(TestFramework? framework) => framework switch
    {
        null => null,
        TestFramework.Xunit => "xUnit",
        TestFramework.Nunit => "NUnit",
        TestFramework.Mstest => "MSTest",
        TestFramework.Vitest => "Vitest",
        TestFramework.Jest => "Jest",
        TestFramework.Playwright => "Playwright",
        TestFramework.Mocha => "Mocha",
        TestFramework.Pytest => "pytest",
        TestFramework.Unittest => "unittest",
        TestFramework.GoTest => "go test",
        TestFramework.RustTest => "built-in",
        _ => throw new ArgumentOutOfRangeException(nameof(framework), framework, "Unapproved test framework."),
    };

    private Result<AnalysisReadingProjection> Project(
        ReadingModelResult model, IReadOnlyList<ValidationRemoval> removals)
    {
        var removalsResult = ReadingModelProtocolMapper.ToProtocol(removals);
        if (removalsResult.IsFailure)
        {
            return Result.ErrorFromResult<AnalysisReadingProjection>(removalsResult);
        }

        var modelJson = protocolSerializer.SerializeDocument(model);
        if (modelJson.IsFailure)
        {
            return Result.ErrorFromResult<AnalysisReadingProjection>(modelJson);
        }

        var removalsJson = protocolSerializer.SerializeDocument(removalsResult.Data!);
        if (removalsJson.IsFailure)
        {
            return Result.ErrorFromResult<AnalysisReadingProjection>(removalsJson);
        }

        return new AnalysisReadingProjection(modelJson.Data!, removalsJson.Data!);
    }

    private AnalysisReadingProjection? ProjectOrNull(ReadingModelResult model, IReadOnlyList<ValidationRemoval> removals)
    {
        var result = this.Project(model, removals);
        return result.IsSuccess ? result.Data : null;
    }
}
