namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Defines the observable state of the stored provider profile.
/// </summary>
public enum ProviderProfileStateKind
{
    /// <summary>
    ///     No provider profile file exists.
    /// </summary>
    Absent,

    /// <summary>
    ///     A valid provider profile is stored.
    /// </summary>
    Configured,

    /// <summary>
    ///     A provider profile file exists but cannot be read as a valid profile.
    /// </summary>
    Unreadable,
}
