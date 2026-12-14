using System.Text.Json;
using ChangeLens.Engine.ProviderSettings.Constants;
using ChangeLens.Engine.ProviderSettings.Interfaces;
using ChangeLens.Engine.ProviderSettings.Models;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.ProviderSettings.Handlers;

/// <summary>
///     Handles the action that lists the bundled models for one provider.
/// </summary>
/// <remarks>
///     The host registers this handler as scoped.
/// </remarks>
/// <param name="settingsService">The provider settings service. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The strict engine protocol serializer. Cannot be <see langword="null" />.</param>
internal sealed class ProviderSettingsModelsHandler(
    IProviderSettingsService settingsService,
    IEngineProtocolSerializer protocolSerializer) : IActionHandler
{
    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => ProviderSettingsActionConstants.ModelsAction;

    /// <inheritdoc />
    public Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind == JsonValueKind.Undefined)
        {
            return Task.FromResult<ProtocolResponse>(ProtocolResponseFactory.MissingParameters(request.RequestId, Action));
        }

        var parametersResult = protocolSerializer.DeserializeParameters<ProviderSettingsModelsParameters>(
            request.Parameters, Action);
        if (parametersResult.IsFailure)
        {
            return Task.FromResult<ProtocolResponse>(ProtocolResponseFactory.CreateError(request.RequestId, parametersResult.Errors));
        }

        var result = settingsService.ListModels(parametersResult.Data!.Provider);
        return Task.FromResult(ProtocolResponseFactory.FromResult(request.RequestId, result));
    }
}
