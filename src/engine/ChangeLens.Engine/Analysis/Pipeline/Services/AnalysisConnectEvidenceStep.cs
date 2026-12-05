using System.Diagnostics;
using ChangeLens.Core.Analysis.ContextPolicy.Interfaces;
using ChangeLens.Core.Analysis.EvidenceBinder.Interfaces;
using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.Analysis.EvidenceGraph.Interfaces;
using ChangeLens.Core.Analysis.RelatedTests.Interfaces;
using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Engine.Analysis.Pipeline.Helpers;
using ChangeLens.Engine.Analysis.Pipeline.Interfaces;
using ChangeLens.Engine.Analysis.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Engine.Analysis.Pipeline.Services;

/// <summary>
///     Executes the deterministic evidence-connection stage to discover related tests, build and disclose the evidence
///     graph, list the frozen tree, and assemble the evidence binder.
/// </summary>
/// <remarks>
///     Registered as a scoped service. The implementation may depend on services registered with any lifetime and does
///     not need to be thread-safe.
/// </remarks>
/// <param name="store">The durable analysis run store. Cannot be <see langword="null" />.</param>
/// <param name="relatedTestService">The static related-test discovery service. Cannot be <see langword="null" />.</param>
/// <param name="graphService">The evidence-graph builder service. Cannot be <see langword="null" />.</param>
/// <param name="policyService">The context-disclosure policy service. Cannot be <see langword="null" />.</param>
/// <param name="treeReaderFactory">The factory for frozen-revision tree readers. Cannot be <see langword="null" />.</param>
/// <param name="binderService">The evidence-binder assembly service. Cannot be <see langword="null" />.</param>
/// <param name="logger">The connection step logger. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisConnectEvidenceStep(
    IAnalysisRunStore store,
    IRelatedTestDiscoveryService relatedTestService,
    IEvidenceGraphService graphService,
    IContextPolicyService policyService,
    IFrozenGitTreeReaderFactory treeReaderFactory,
    IEvidenceBinderService binderService,
    ILogger<AnalysisConnectEvidenceStep> logger) : IAnalysisConnectEvidenceStep
{
    /// <inheritdoc />
    public async Task<AnalysisStepResult<ConnectEvidenceStepOutput>> ExecuteAsync(
        Guid runId, CollectEvidenceStepOutput collectOutput, CancellationToken userCancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var detail = collectOutput.Detail;
        var capture = collectOutput.Capture;
        var manifest = capture.Manifest;
        var canonicalPath = detail.Repository.CanonicalPath;

        var relatedTestResult = await relatedTestService.DiscoverAsync(canonicalPath, manifest, userCancellationToken);
        if (relatedTestResult.IsFailure)
        {
            return AnalysisStepResult<ConnectEvidenceStepOutput>.Failed(
                AnalysisStepId.ConnectEvidence, relatedTestResult.Errors);
        }

        var relatedTests = relatedTestResult.Data!;
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.RecordRelatedTestsAsync(
                runId, relatedTests.TotalLinkedCases, DescribeRelatedTests(relatedTests), CancellationToken.None),
            "record the related-test summary");

        var graphResult = await graphService.BuildAsync(
            canonicalPath, manifest, collectOutput.Anatomy, collectOutput.Ranking, userCancellationToken);
        if (graphResult.IsFailure)
        {
            return AnalysisStepResult<ConnectEvidenceStepOutput>.Failed(
                AnalysisStepId.ConnectEvidence, graphResult.Errors);
        }

        var graph = graphResult.Data!;
        var policy = policyService.Apply(graph, userCancellationToken);
        AnalysisPipelineStoreGuard.EnsureSuccess(
            await store.RecordDisclosedEvidenceNodeCountAsync(runId, policy.DisclosedNodes.Count, CancellationToken.None),
            "record the disclosed evidence node count");

        var readerResult = treeReaderFactory.Open(canonicalPath, manifest);
        if (readerResult.IsFailure)
        {
            return AnalysisStepResult<ConnectEvidenceStepOutput>.Failed(
                AnalysisStepId.ConnectEvidence, readerResult.Errors);
        }

        var afterTreeResult = await readerResult.Data!.ListTreeAsync(userCancellationToken);
        if (afterTreeResult.IsFailure)
        {
            return AnalysisStepResult<ConnectEvidenceStepOutput>.Failed(
                AnalysisStepId.ConnectEvidence, afterTreeResult.Errors);
        }

        var runContext = new EvidenceBinderRunContext(
            detail.RunId, detail.Comparison.Target, detail.CapturedAtUnixMilliseconds ?? 0);
        var binderRequest = new EvidenceBinderRequest(
            runContext, capture, policy, afterTreeResult.Data!, collectOutput.Anatomy, detail.ChangeContext);
        var binderResult = binderService.Assemble(binderRequest, userCancellationToken);
        if (binderResult.IsFailure)
        {
            return AnalysisStepResult<ConnectEvidenceStepOutput>.Failed(
                AnalysisStepId.ConnectEvidence, binderResult.Errors);
        }

        logger.LogInformation(
            "Analysis run {RunId} linked {RelatedTestCount} test case(s) across {RelatedFileCount} file(s), disclosed "
            + "{DisclosedCount} evidence node(s), and assembled the binder in {ElapsedMilliseconds:0.000} ms.",
            runId, relatedTests.TotalLinkedCases, relatedTests.TotalLinkedFiles, policy.DisclosedNodes.Count,
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        return AnalysisStepResult<ConnectEvidenceStepOutput>.Completed(
            new AnalysisRunStepOutcome(AnalysisStepId.ConnectEvidence, AnalysisRunStepState.Succeeded, null),
            new ConnectEvidenceStepOutput(
                detail, capture, collectOutput.Profile, collectOutput.Anatomy, collectOutput.Ranking, collectOutput.Symbols,
                graph, policy, binderResult.Data!, relatedTests));
    }

    private static string DescribeRelatedTests(RelatedTestDiscovery discovery) =>
        $"{discovery.TotalLinkedCases} {(discovery.TotalLinkedCases == 1 ? "test" : "tests")} across "
        + $"{discovery.TotalLinkedFiles} {(discovery.TotalLinkedFiles == 1 ? "file" : "files")} (static)";
}
