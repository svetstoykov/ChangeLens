using ChangeLens.Engine.ProviderSettings.Constants;
using ChangeLens.Engine.ProviderSettings.Interfaces;
using ChangeLens.Engine.Protocol.Helpers;
using ChangeLens.Engine.Protocol.Interfaces;
using ChangeLens.Engine.Protocol.Models;

namespace ChangeLens.Engine.ProviderSettings.Handlers;

/// <summary>
///     Handles the action that reads the saved provider settings.
/// </summary>
/// <remarks>
///     The host registers this handler as scoped.
/// </remarks>
/// <param name="settingsService">The provider settings service. Cannot be <see langword="null" />.</param>
internal sealed class ProviderSettingsGetHandler(IProviderSettingsService settingsService) : IActionHandler
{
    /// <summary>Gets the protocol action handled by this instance.</summary>
    /// <inheritdoc />
    public static string Action => ProviderSettingsActionConstants.GetAction;

    /// <inheritdoc />
    public async Task<ProtocolResponse> HandleAsync(EngineProtocolRequest request, CancellationToken cancellationToken)
    {
        var result = await settingsService.GetAsync(cancellationToken);
        return ProtocolResponseFactory.FromResult(request.RequestId, result);
    }
}
