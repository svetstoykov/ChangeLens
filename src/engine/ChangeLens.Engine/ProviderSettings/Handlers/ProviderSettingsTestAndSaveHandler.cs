using System.Text.Json;
using ChangeLens.Engine.ProviderSettings.Constants;
using ChangeLens.Engine.ProviderSettings.Interfaces;
using ChangeLens.Engine.ProviderSettings.Models;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.ProviderSettings.Handlers;

/// <summary>
///     Handles the action that tests and saves one provider profile.
/// </summary>
/// <remarks>
///     The host registers this handler as scoped.
/// </remarks>
/// <param name="settingsService">The provider settings service. Cannot be <see langword="null" />.</param>
/// <param name="protocolSerializer">The strict engine protocol serializer. Cannot be <see langword="null" />.</param>
internal sealed class ProviderSettingsTestAndSaveHandler(
    IProviderSettingsService settingsService,
    IEngineProtocolSerializer protocolSerializer) : IActionHandler
{
    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => ProviderSettingsActionConstants.TestAndSaveAction;

    /// <inheritdoc />
    public async Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind == JsonValueKind.Undefined)
        {
            return ProtocolResponseFactory.MissingParameters(request.RequestId, Action);
        }

        var parametersResult = protocolSerializer.DeserializeParameters<ProviderSettingsTestAndSaveParameters>(
            request.Parameters, Action);
        if (parametersResult.IsFailure)
        {
            return ProtocolResponseFactory.CreateError(request.RequestId, parametersResult.Errors);
        }

        var result = await settingsService.TestAndSaveAsync(parametersResult.Data!, cancellationToken);
        return ProtocolResponseFactory.FromResult(request.RequestId, result);
    }
}
