using System.IO;

namespace ChangeLens.Infrastructure.ProviderSettings.Constants;

/// <summary>
///     Provides the stable file-system values for provider profile persistence.
/// </summary>
public static class ProviderSettingsStoreConstants
{
    /// <summary>
    ///     The file name of the stored provider profile.
    /// </summary>
    public const string ProfileFileName = "provider-profile.json";

    /// <summary>
    ///     The prefix of a temporary profile file written before replacement.
    /// </summary>
    internal const string TemporaryFileNamePrefix = "provider-profile.";

    /// <summary>
    ///     The suffix of a temporary profile file written before replacement.
    /// </summary>
    internal const string TemporaryFileNameSuffix = ".tmp";

    /// <summary>
    ///     The buffer size used for provider profile file reads.
    /// </summary>
    internal const int FileBufferSize = 4 * 1024;

    /// <summary>
    ///     The user-only Unix mode applied to the profile file.
    /// </summary>
    internal const UnixFileMode UnixProfileFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
}
