namespace ChangeLens.Engine.ProviderSettings.Constants;

/// <summary>
///     Provides fixed action names for provider settings protocol requests.
/// </summary>
internal static class ProviderSettingsActionConstants
{
    /// <summary>Defines the action that reads the saved provider settings.</summary>
    internal const string GetAction = "providerSettings.get";

    /// <summary>Defines the action that lists the bundled models for one provider.</summary>
    internal const string ModelsAction = "providerSettings.models";

    /// <summary>Defines the action that tests and saves one provider profile.</summary>
    internal const string TestAndSaveAction = "providerSettings.testAndSave";

    /// <summary>Defines the action that removes the saved provider profile.</summary>
    internal const string RemoveAction = "providerSettings.remove";
}
