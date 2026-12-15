using ChangeLens.Core.ModelCompletion.Constants;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Engine.ProviderSettings.Helpers;

/// <summary>
///     Maps one model-completion failure to the safe provider-settings connection-test code.
/// </summary>
internal static class ProviderSettingsProbeFailureMapper
{
    /// <summary>
    ///     Maps a completion failure code to its fixed provider-settings test failure.
    /// </summary>
    /// <param name="error">The completion failure. Cannot be <see langword="null" />.</param>
    /// <returns>A safe connection-test failure that carries no provider text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error" /> is <see langword="null" />.</exception>
    internal static OperationError Map(OperationError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return error.Code switch
        {
            ModelCompletionErrorCode.Unauthorized => OperationError.Unauthorized(
                "The provider rejected the supplied credentials.", ProviderSettingsErrorCode.TestBadCredentials),
            ModelCompletionErrorCode.ModelUnavailable => OperationError.ExternalDependencyFailure(
                "The provider did not find the selected model.", ProviderSettingsErrorCode.TestModelUnavailable),
            ModelCompletionErrorCode.RateLimited => OperationError.ExternalDependencyFailure(
                "The provider rate limit was reached.", ProviderSettingsErrorCode.TestRateLimited),
            ModelCompletionErrorCode.Timeout => OperationError.Timeout(
                "The provider did not answer before the connection-test deadline.", ProviderSettingsErrorCode.TestTimedOut),
            ModelCompletionErrorCode.ProviderUnavailable => OperationError.ExternalDependencyFailure(
                "The provider could not be reached.", ProviderSettingsErrorCode.TestUnreachable),
            ModelCompletionErrorCode.MalformedResponse or ModelCompletionErrorCode.EmptyReply
                or ModelCompletionErrorCode.Refused or ModelCompletionErrorCode.InputTooLarge
                or ModelCompletionErrorCode.RequestFailed => OperationError.ExternalDependencyFailure(
                    "The provider did not return the required connection-test reply.",
                    ProviderSettingsErrorCode.TestInvalidResponse),
            _ => OperationError.ExternalDependencyFailure(
                "The provider connection test failed.", ProviderSettingsErrorCode.TestRequestFailed),
        };
    }
}
