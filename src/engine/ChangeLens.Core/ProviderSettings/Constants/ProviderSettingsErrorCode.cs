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
    public const string StorageFailure = "providerSettings.storageFailure";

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
