namespace ChangeLens.Engine.ProviderSettings.Constants;

/// <summary>
///     Provides the stable protocol literals for provider settings exchanges.
/// </summary>
internal static class ProviderSettingsProtocolConstants
{
    /// <summary>The state returned when no provider profile is stored.</summary>
    internal const string AbsentState = "absent";

    /// <summary>The state returned when a provider profile is stored.</summary>
    internal const string ConfiguredState = "configured";

    /// <summary>The state returned when a stored provider profile cannot be read.</summary>
    internal const string UnreadableState = "unreadable";

    /// <summary>The state returned after a profile is saved.</summary>
    internal const string SavedState = "saved";

    /// <summary>The state returned after a profile is removed.</summary>
    internal const string RemovedState = "removed";

    /// <summary>The key mode that keeps the stored API key.</summary>
    internal const string ReuseKeyMode = "reuse";

    /// <summary>The key mode that replaces the stored API key.</summary>
    internal const string ReplaceKeyMode = "replace";

    /// <summary>The exact system instruction sent to the provider during the connection test.</summary>
    internal const string ProbeSystemMessage = "Reply with exactly this JSON object and nothing else: {\"ok\":true}";

    /// <summary>The exact user message sent to the provider during the connection test.</summary>
    internal const string ProbeUserMessage = "Connection test.";

    /// <summary>The maximum output budget requested by the connection test.</summary>
    internal const int ProbeMaximumOutputTokens = 512;

    /// <summary>The maximum time allowed for the connection test.</summary>
    internal static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(30);
}
