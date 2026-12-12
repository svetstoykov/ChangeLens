using System.Text.Json;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Interfaces;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.AnalysisRuns.Handlers;

/// <summary>
///     Handles the action that looks up the most recently completed analysis run for a repository.
/// </summary>
/// <remarks>
///     The host registers this handler as scoped.
/// </remarks>
/// <param name="coordinator">The analysis-run coordinator. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The strict engine protocol serializer. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisGetLastHandler(IAnalysisRunCoordinator coordinator, IEngineProtocolSerializer protocolSerializer) : IActionHandler
{
    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => AnalysisActionConstants.GetLastAction;

    /// <inheritdoc />
    public async Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind == JsonValueKind.Undefined)
        {
            return ProtocolResponseFactory.MissingParameters(request.RequestId, Action);
        }

        var parametersResult = protocolSerializer.DeserializeParameters<AnalysisGetLastParameters>(request.Parameters, Action);
        if (parametersResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, parametersResult.Errors);
        }

        var referenceResult = await coordinator.GetLastCompletedAsync(parametersResult.Data!.Path, cancellationToken);
        if (referenceResult.IsFailure)
        {
            return ProtocolResponseFactory.FromResult(request.RequestId,
                Result.ErrorFromResult<AnalysisGetLastResult>(referenceResult));
        }

        if (referenceResult.Data is null)
        {
            return ProtocolResponseFactory.FromResult(request.RequestId,
                Result.Success<AnalysisGetLastResult>(new NoneAnalysisGetLastResult()));
        }

        var run = new AnalysisLastRunResult(
            referenceResult.Data.RunId.ToString(),
            referenceResult.Data.Target,
            referenceResult.Data.CompletedAtUnixMilliseconds);
        return ProtocolResponseFactory.FromResult(request.RequestId,
            Result.Success<AnalysisGetLastResult>(new FoundAnalysisGetLastResult(run)));
    }
}
