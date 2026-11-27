namespace ChangeLens.Engine.Preferences.Constants;

/// <summary>
///     Provides stable protocol actions for approved preferences.
/// </summary>
internal static class PreferenceActionConstants
{
    /// <summary>The action that reads the stored color-theme preference.</summary>
    internal const string GetColorThemeAction = "preferences.getColorTheme";

    /// <summary>The action that stores the color-theme preference.</summary>
    internal const string SetColorThemeAction = "preferences.setColorTheme";
}
