using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Helpers;
using ChangeLens.Engine.AnalysisRuns.Interfaces;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.AnalysisRuns.Handlers;

/// <summary>
///     Handles the action that lists the terminal analysis runs of a repository.
/// </summary>
/// <remarks>
///     The host registers this handler as scoped.
/// </remarks>
/// <param name="coordinator">The analysis-run coordinator. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The strict engine protocol serializer. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisListRunsHandler(IAnalysisRunCoordinator coordinator, IEngineProtocolSerializer protocolSerializer) : IActionHandler
{
    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => AnalysisActionConstants.ListRunsAction;

    /// <inheritdoc />
    public async Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind == JsonValueKind.Undefined)
        {
            return ProtocolResponseFactory.MissingParameters(request.RequestId, Action);
        }

        var parametersResult = protocolSerializer.DeserializeParameters<AnalysisListRunsParameters>(request.Parameters, Action);
        if (parametersResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, parametersResult.Errors);
        }

        var historyResult = await coordinator.GetHistoryAsync(parametersResult.Data!.Path, cancellationToken);
        if (historyResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, historyResult.Errors);
        }

        var runs = new List<AnalysisRunHistoryResult>(historyResult.Data!.Count);
        foreach (var entry in historyResult.Data!)
        {
            var stateResult = AnalysisRunSummaryMapper.ToStateString(entry.State);
            if (stateResult.IsFailure)
            {
                return ProtocolResponseFactory.CreateError(request.RequestId, stateResult.Errors);
            }

            runs.Add(new AnalysisRunHistoryResult(
                entry.RunId.ToString(),
                entry.RequestedAtUnixMilliseconds,
                entry.TerminalAtUnixMilliseconds,
                stateResult.Data!,
                entry.Target,
                entry.Source,
                entry.FailureCode,
                ToFindingCounts(entry.FindingCounts),
                entry.ExcludedUncommittedTotal,
                ToFreshness(entry.Freshness)));
        }

        var result = new AnalysisListRunsResult(runs);
        return ProtocolResponseFactory.FromResult(request.RequestId, Result.Success(result));
    }

    private static AnalysisFindingCountsResult? ToFindingCounts(AnalysisRunFindingCounts? counts) =>
        counts is null ? null : new AnalysisFindingCountsResult(counts.Critical, counts.Warning, counts.Question);

    private static string ToFreshness(AnalysisRunFreshness freshness) => freshness switch
    {
        AnalysisRunFreshness.Current => AnalysisHistoryProtocolConstants.FreshnessCurrent,
        AnalysisRunFreshness.Stale => AnalysisHistoryProtocolConstants.FreshnessStale,
        AnalysisRunFreshness.Unknown => AnalysisHistoryProtocolConstants.FreshnessUnknown,
        _ => throw new ArgumentOutOfRangeException(nameof(freshness), freshness, "The run freshness is not supported."),
    };
}
