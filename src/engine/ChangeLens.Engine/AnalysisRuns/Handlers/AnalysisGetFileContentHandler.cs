using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.Analysis.ReadingModel.Constants;
using ChangeLens.Engine.Analysis.ReadingModel.Helpers;
using ChangeLens.Engine.Analysis.ReadingModel.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Helpers;
using ChangeLens.Engine.AnalysisRuns.Interfaces;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.Protocol.Constants;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.AnalysisRuns.Handlers;

/// <summary>
///     Handles the action that reads one side of one file from a completed analysis run.
/// </summary>
/// <remarks>
///     <para>
///         A path outside the run's manifest resolves against the blob a stored reading-model citation names for that path and
///         side. A reply whose serialized form exceeds <see cref="AnalysisRunLimits.FileAccessMaximumSerializedReplyBytes" />
///         becomes a text-free <c>tooLarge</c> reply so no reply can exceed the desktop shell's response limit.
///     </para>
///     <para>The host registers this handler as scoped.</para>
/// </remarks>
/// <param name="fileAccess">The run file-access service. Cannot be <see langword="null" />.</param>
/// <param name="coordinator">The analysis-run coordinator. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The strict engine protocol serializer. Cannot be <see langword="null" />.</param>
internal sealed class AnalysisGetFileContentHandler(
    IRunFileAccessService fileAccess,
    IAnalysisRunCoordinator coordinator,
    IEngineProtocolSerializer protocolSerializer) : IActionHandler
{
    private static readonly OperationError UnreadableReadingModel = OperationError.InternalError(
        "The stored reading model of the completed run is not readable.", AnalysisProtocolErrorCode.UnreadableReadingModel);

    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => AnalysisActionConstants.GetFileContentAction;

    /// <inheritdoc />
    public async Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind == JsonValueKind.Undefined)
        {
            return ProtocolResponseFactory.MissingParameters(request.RequestId, Action);
        }

        var parametersResult = protocolSerializer.DeserializeParameters<AnalysisGetFileContentParameters>(request.Parameters, Action);
        if (parametersResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, parametersResult.Errors);
        }

        var parameters = parametersResult.Data!;
        if (!AnalysisFileAccessMapper.TryParseSide(parameters.Side, out var side))
        {
            return ProtocolResponseFactory.FromError(request.RequestId,
                OperationError.Validation($"The {Action} action requires a before or after side.", EngineErrorCode.InvalidRequest));
        }

        if (!Guid.TryParse(parameters.RunId, out var runId))
        {
            return ProtocolResponseFactory.FromError(request.RequestId,
                OperationError.NotFound("No analysis run matches the supplied identifier.", AnalysisErrorCode.UnknownRun));
        }

        var contentResult = await fileAccess.ReadFileAsync(runId, parameters.Path, side, null, cancellationToken);
        if (contentResult.IsFailure && contentResult.Errors.Any(static error => error.Code == AnalysisErrorCode.FileNotInRun))
        {
            var citedResult = await this.FindCitedObjectIdAsync(runId, parameters, cancellationToken);
            if (citedResult.IsFailure)
            {
                return ProtocolResponseFactory.CreateError(request.RequestId, citedResult.Errors);
            }

            if (citedResult.Data is { } citedObjectId)
            {
                contentResult = await fileAccess.ReadFileAsync(runId, parameters.Path, side, citedObjectId, cancellationToken);
            }
        }

        if (contentResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, contentResult.Errors);
        }

        var content = AnalysisFileAccessMapper.ToProtocol(contentResult.Data!);
        var response = ProtocolResponseFactory.FromResult(request.RequestId, Result.Success(content));
        var sizeResult = protocolSerializer.GetSerializedUtf8ByteCount(response);
        if (sizeResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, sizeResult.Errors);
        }

        return sizeResult.Data > AnalysisRunLimits.FileAccessMaximumSerializedReplyBytes
            ? ProtocolResponseFactory.FromResult(request.RequestId, Result.Success(AnalysisFileAccessMapper.ToTooLarge(content)))
            : response;
    }

    private async Task<Result<string?>> FindCitedObjectIdAsync(
        Guid runId, AnalysisGetFileContentParameters parameters, CancellationToken cancellationToken)
    {
        var projectionResult = await coordinator.GetReadingProjectionAsync(runId, cancellationToken);
        if (projectionResult.IsFailure)
        {
            return Result.ErrorFromResult<string?>(projectionResult);
        }

        if (projectionResult.Data is not { } projection)
        {
            return Result.Success<string?>(null);
        }

        var readingModelResult = protocolSerializer.DeserializeDocument<ReadingModelResult>(
            StoredReadingModelUpgrader.Upgrade(projection.ReadingModelJson), UnreadableReadingModel);
        if (readingModelResult.IsFailure)
        {
            return Result.ErrorFromResult<string?>(readingModelResult);
        }

        var citation = readingModelResult.Data!.Citations.FirstOrDefault(candidate =>
            string.Equals(candidate.Path, parameters.Path, StringComparison.Ordinal)
            && string.Equals(candidate.Side, parameters.Side, StringComparison.Ordinal));
        if (citation is not null)
        {
            return Result.Success<string?>(citation.ObjectId);
        }

        if (string.Equals(parameters.Side, ReadingModelProtocolConstants.SideAfter, StringComparison.Ordinal))
        {
            var relatedTest = readingModelResult.Data.Structural.RelatedTests.Files.FirstOrDefault(candidate =>
                string.Equals(candidate.Path, parameters.Path, StringComparison.Ordinal));
            if (relatedTest is not null)
            {
                return Result.Success<string?>(relatedTest.ObjectId);
            }
        }

        return Result.Success<string?>(null);
    }
}
