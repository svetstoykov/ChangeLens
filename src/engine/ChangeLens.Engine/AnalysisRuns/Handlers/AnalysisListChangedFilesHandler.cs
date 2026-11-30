using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Helpers;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.AnalysisRuns.Handlers;

/// <summary>
///     Handles the action that lists the files changed by one completed analysis run.
/// </summary>
/// <remarks>
///     The host registers this handler as scoped.
/// </remarks>
/// <param name="fileAccess">The run file-access service. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The strict engine protocol serializer. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisListChangedFilesHandler(IRunFileAccessService fileAccess, IEngineProtocolSerializer protocolSerializer) : IActionHandler
{
    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => AnalysisActionConstants.ListChangedFilesAction;

    /// <inheritdoc />
    public async Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind == JsonValueKind.Undefined)
        {
            return ProtocolResponseFactory.MissingParameters(request.RequestId, Action);
        }

        var parametersResult = protocolSerializer.DeserializeParameters<AnalysisListChangedFilesParameters>(request.Parameters, Action);
        if (parametersResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, parametersResult.Errors);
        }

        if (!Guid.TryParse(parametersResult.Data!.RunId, out var runId))
        {
            return ProtocolResponseFactory.FromError(request.RequestId,
                OperationError.NotFound("No analysis run matches the supplied identifier.", AnalysisErrorCode.UnknownRun));
        }

        var filesResult = await fileAccess.ListChangedFilesAsync(runId, cancellationToken);
        if (filesResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, filesResult.Errors);
        }

        var result = new AnalysisListChangedFilesResult(filesResult.Data!.Select(AnalysisFileAccessMapper.ToProtocol).ToArray());
        return ProtocolResponseFactory.FromResult(request.RequestId, Result.Success(result));
    }
}
