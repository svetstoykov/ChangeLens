using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Interfaces;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.AnalysisRuns.Handlers;

/// <summary>
///     Handles the action that starts an analysis run.
/// </summary>
/// <remarks>
///     The host registers this handler as scoped.
/// </remarks>
/// <param name="coordinator">The analysis-run coordinator. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The strict engine protocol serializer. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisStartHandler(IAnalysisRunCoordinator coordinator, IEngineProtocolSerializer protocolSerializer) : IActionHandler
{
    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => AnalysisActionConstants.StartAction;

    /// <inheritdoc />
    public async Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind == JsonValueKind.Undefined)
        {
            return ProtocolResponseFactory.MissingParameters(request.RequestId, Action);
        }

        var parametersResult = protocolSerializer.DeserializeParameters<AnalysisStartParameters>(request.Parameters, Action);
        if (parametersResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, parametersResult.Errors);
        }

        var parameters = parametersResult.Data!;
        var outcomeResult = await coordinator.StartAsync(parameters.Path, parameters.Target, parameters.Source,
            parameters.FreshnessToken, parameters.ChangeContext, parameters.ProviderRevision, cancellationToken);
        if (outcomeResult.IsFailure)
        {
            return ProtocolResponseFactory.FromResult(request.RequestId, Result.ErrorFromResult<AnalysisStartResult>(outcomeResult));
        }

        AnalysisStartResult mapped = outcomeResult.Data!.Kind switch
        {
            AnalysisStartOutcomeKind.Accepted => new AcceptedAnalysisStartResult(
                outcomeResult.Data.RunId!.Value.ToString(),
                outcomeResult.Data.RequestedAtUnixMilliseconds!.Value),
            AnalysisStartOutcomeKind.RejectedStale => new RejectedStaleAnalysisStartResult(),
            AnalysisStartOutcomeKind.RejectedActive => new RejectedActiveAnalysisStartResult(outcomeResult.Data.ActiveRunId!.Value.ToString()),
            _ => throw new ArgumentOutOfRangeException(nameof(outcomeResult), outcomeResult.Data.Kind, "Unapproved start outcome."),
        };
        return ProtocolResponseFactory.FromResult(request.RequestId, Result.Success(mapped));
    }
}
