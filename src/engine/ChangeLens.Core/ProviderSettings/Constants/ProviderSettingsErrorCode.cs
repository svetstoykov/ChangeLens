namespace ChangeLens.Core.ProviderSettings.Constants;

/// <summary>
///     Provides stable error codes for the AI provider settings capability.
/// </summary>
public static class ProviderSettingsErrorCode
{
    /// <summary>
    ///     The supplied provider profile violates one or more field rules.
    /// </summary>
    public const string InvalidProfile = "providerSettings.invalidProfile";

    /// <summary>
    ///     The serialized provider profile exceeds the supported size bound.
    /// </summary>
    public const string ProfileTooLarge = "providerSettings.profileTooLarge";

    /// <summary>
    ///     A stored provider profile cannot be parsed or validated.
    /// </summary>
    public const string Unreadable = "providerSettings.unreadable";

    /// <summary>
    ///     The provider profile file could not be read, replaced, or removed.
    /// </summary>
    public const string StorageFailed = "providerSettings.storageFailed";

    /// <summary>
    ///     The provider profile file could not be read, replaced, or removed.
    /// </summary>
    public const string StorageFailure = StorageFailed;

    /// <summary>
    ///     The supplied expected revision does not match the stored provider profile state.
    /// </summary>
    public const string StaleRevision = "providerSettings.staleRevision";

    /// <summary>
    ///     An analysis run is active or pending, so the provider profile cannot change.
    /// </summary>
    public const string Busy = "providerSettings.busy";

    /// <summary>
    ///     No provider profile is configured for an operation that requires one.
    /// </summary>
    public const string NotConfigured = "providerSettings.notConfigured";

    /// <summary>
    ///     The profile changed after the run accepted its revision.
    /// </summary>
    public const string Changed = "providerSettings.changed";

    /// <summary>
    ///     The provider rejected the supplied credentials during the connection test.
    /// </summary>
    public const string TestBadCredentials = "providerSettings.test.badCredentials";

    /// <summary>
    ///     The provider did not find the selected model during the connection test.
    /// </summary>
    public const string TestModelUnavailable = "providerSettings.test.modelUnavailable";

    /// <summary>
    ///     The provider returned an unusable connection-test reply.
    /// </summary>
    public const string TestInvalidResponse = "providerSettings.test.invalidResponse";

    /// <summary>
    ///     The provider rate limit rejected the connection test.
    /// </summary>
    public const string TestRateLimited = "providerSettings.test.rateLimited";

    /// <summary>
    ///     The connection test exceeded its deadline.
    /// </summary>
    public const string TestTimedOut = "providerSettings.test.timedOut";

    /// <summary>
    ///     The connection test could not reach the provider.
    /// </summary>
    public const string TestUnreachable = "providerSettings.test.unreachable";

    /// <summary>
    ///     The connection test failed without a more specific classification.
    /// </summary>
    public const string TestRequestFailed = "providerSettings.test.requestFailed";

    /// <summary>
    ///     The supplied provider identifier is not supported.
    /// </summary>
    public const string InvalidProvider = "providerSettings.invalidProvider";

    /// <summary>
    ///     The supplied model identifier violates the model field rules.
    /// </summary>
    public const string InvalidModel = "providerSettings.invalidModel";

    /// <summary>
    ///     The supplied context, output, or input limit violates the shared limit rules.
    /// </summary>
    public const string InvalidLimits = "providerSettings.invalidLimits";

    /// <summary>
    ///     The provider accepts only catalog models and the supplied identifier is manual.
    /// </summary>
    public const string ManualEntryNotAllowed = "providerSettings.manualEntryNotAllowed";

    /// <summary>
    ///     The catalog records the supplied model identifier as capability-incompatible.
    /// </summary>
    public const string IncompatibleModel = "providerSettings.incompatibleModel";

    /// <summary>
    ///     The bundled provider model catalog cannot be read.
    /// </summary>
    public const string CatalogUnreadable = "providerSettings.catalogUnreadable";
}
