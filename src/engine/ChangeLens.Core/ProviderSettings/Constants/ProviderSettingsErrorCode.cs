namespace ChangeLens.Core.ProviderSettings.Constants;

/// <summary>
///     Provides stable error codes for the AI provider profile capability.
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
}
