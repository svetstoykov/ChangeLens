using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Infrastructure.ProviderSettings.Constants;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;

/// <summary>
///     Provides the profile values and strict JSON documents shared by provider settings tests.
/// </summary>
internal static class ProviderProfileFixtures
{
    /// <summary>
    ///     The sentinel key that must never appear in logs, errors, or profile text.
    /// </summary>
    internal const string SentinelApiKey = "sk-test-SENTINEL-0001";

    /// <summary>
    ///     The valid hosted profile document whose values match <see cref="CreateHostedProfile" /> for OpenAI.
    /// </summary>
    internal const string ValidHostedDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"inputLimitTokens":100000,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     The valid local profile document whose values match <see cref="CreateLocalProfile" />.
    /// </summary>
    internal const string ValidLocalDocument =
        """{"version":1,"revision":"rev-local","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":32768,"maxOutputTokens":8192,"port":11434}""";

    /// <summary>
    ///     A truncated JSON object.
    /// </summary>
    internal const string InvalidJsonDocument = """{"version":1,"revision":""";

    /// <summary>
    ///     A JSON array rather than an object.
    /// </summary>
    internal const string NonObjectDocument = "[]";

    /// <summary>
    ///     A document with a property outside the version 1 set.
    /// </summary>
    internal const string UnknownPropertyDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test-SENTINEL-0001","unexpected":true}""";

    /// <summary>
    ///     A document that repeats the revision property.
    /// </summary>
    internal const string DuplicatePropertyDocument =
        """{"version":1,"revision":"rev-1","revision":"rev-2","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A document with an unsupported schema version.
    /// </summary>
    internal const string VersionTwoDocument =
        """{"version":2,"revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A document with an unknown provider identifier.
    /// </summary>
    internal const string InvalidProviderDocument =
        """{"version":1,"revision":"rev-1","provider":"unknown","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A document that pairs a hosted provider with the local connection.
    /// </summary>
    internal const string InvalidConnectionDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"local","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A document whose maximum output tokens exceed its context window.
    /// </summary>
    internal const string MaxOutputAboveContextDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":1000,"maxOutputTokens":2000,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A document whose model value carries surrounding whitespace.
    /// </summary>
    internal const string UntrimmedModelDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"apiKey","model":" provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A hosted document without an API key.
    /// </summary>
    internal const string MissingApiKeyDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192}""";

    /// <summary>
    ///     A local document with an API key.
    /// </summary>
    internal const string LocalWithApiKeyDocument =
        """{"version":1,"revision":"rev-local","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":32768,"maxOutputTokens":8192,"port":11434,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A local document without a port.
    /// </summary>
    internal const string LocalWithoutPortDocument =
        """{"version":1,"revision":"rev-local","provider":"local","connection":"local","model":"qwen2.5-coder","contextWindowTokens":32768,"maxOutputTokens":8192}""";

    /// <summary>
    ///     A hosted document with a port.
    /// </summary>
    internal const string HostedWithPortDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"port":11434,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     A hosted document whose API key contains whitespace.
    /// </summary>
    internal const string ApiKeyWithWhitespaceDocument =
        """{"version":1,"revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test SENTINEL-0001"}""";

    /// <summary>
    ///     A document whose required version is a string.
    /// </summary>
    internal const string WrongTypeDocument =
        """{"version":"1","revision":"rev-1","provider":"openai","connection":"apiKey","model":"provider/model-1","contextWindowTokens":200000,"maxOutputTokens":8192,"apiKey":"sk-test-SENTINEL-0001"}""";

    /// <summary>
    ///     Gets every document that must read as unreadable.
    /// </summary>
    internal static IReadOnlyList<string> UnreadableDocuments =>
    [
        InvalidJsonDocument,
        NonObjectDocument,
        UnknownPropertyDocument,
        DuplicatePropertyDocument,
        VersionTwoDocument,
        InvalidProviderDocument,
        InvalidConnectionDocument,
        MaxOutputAboveContextDocument,
        UntrimmedModelDocument,
        MissingApiKeyDocument,
        LocalWithApiKeyDocument,
        LocalWithoutPortDocument,
        HostedWithPortDocument,
        ApiKeyWithWhitespaceDocument,
        WrongTypeDocument,
    ];

    /// <summary>
    ///     Creates the hosted profile whose values match <see cref="ValidHostedDocument" /> for one provider.
    /// </summary>
    /// <param name="provider">The hosted provider identifier.</param>
    /// <returns>The valid hosted profile.</returns>
    internal static ProviderProfile CreateHostedProfile(string provider) => new(
        ProviderSettingsConstants.CurrentVersion,
        "rev-1",
        provider,
        ProviderSettingsConstants.ApiKeyConnection,
        "provider/model-1",
        200_000,
        8_192,
        100_000,
        ApiKey: SentinelApiKey);

    /// <summary>
    ///     Creates the local profile whose values match <see cref="ValidLocalDocument" />.
    /// </summary>
    /// <returns>The valid local profile.</returns>
    internal static ProviderProfile CreateLocalProfile() => new(
        ProviderSettingsConstants.CurrentVersion,
        "rev-local",
        ProviderSettingsConstants.LocalProvider,
        ProviderSettingsConstants.LocalConnection,
        "qwen2.5-coder",
        32_768,
        8_192,
        Port: 11_434);

    /// <summary>
    ///     Combines a directory with the stored provider profile file name.
    /// </summary>
    /// <param name="directoryPath">The directory that holds the profile. Cannot be <see langword="null" />.</param>
    /// <returns>The full provider profile file path.</returns>
    internal static string ProfilePath(string directoryPath) =>
        Path.Combine(directoryPath, ProviderSettingsStoreConstants.ProfileFileName);
}
