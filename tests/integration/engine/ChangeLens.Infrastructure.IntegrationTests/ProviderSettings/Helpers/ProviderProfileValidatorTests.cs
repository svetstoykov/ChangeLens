using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Helpers;

/// <summary>
///     Verifies the version 1 provider profile field rules.
/// </summary>
public sealed class ProviderProfileValidatorTests
{
    /// <summary>
    ///     Verifies every supported provider and connection pair, including boundary values, validates.
    /// </summary>
    [Fact]
    public void Validate_AcceptsEverySupportedProvider()
    {
        foreach (var provider in new[]
        {
            ProviderSettingsConstants.OpenAiProvider,
            ProviderSettingsConstants.AnthropicProvider,
            ProviderSettingsConstants.GeminiProvider,
            ProviderSettingsConstants.DeepSeekProvider,
            ProviderSettingsConstants.OpenRouterProvider,
            ProviderSettingsConstants.OpenCodeProvider,
        })
        {
            var result = ProviderProfileValidator.Validate(ProviderProfileFixtures.CreateHostedProfile(provider));

            Assert.True(result.IsSuccess);
        }

        var local = ProviderProfileFixtures.CreateLocalProfile();
        Assert.True(ProviderProfileValidator.Validate(local).IsSuccess);
        Assert.True(ProviderProfileValidator.Validate(local with { Port = ProviderSettingsConstants.MinimumPort }).IsSuccess);
        Assert.True(ProviderProfileValidator.Validate(local with { Port = ProviderSettingsConstants.MaximumPort }).IsSuccess);
        Assert.True(ProviderProfileValidator.Validate(
            ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider) with
            {
                InputLimitTokens = 200_000,
                Revision = new string('r', ProviderSettingsConstants.MaximumRevisionLength),
                Model = new string('m', ProviderSettingsConstants.MaximumModelLength),
                ApiKey = new string('k', ProviderSettingsConstants.MaximumApiKeyLength),
            }).IsSuccess);
    }

    /// <summary>
    ///     Verifies invalid profiles fail with a validation message that names only the offending field.
    /// </summary>
    [Fact]
    public void Validate_RejectsInvalidProfilesWithoutEchoingValues()
    {
        var hosted = ProviderProfileFixtures.CreateHostedProfile(ProviderSettingsConstants.OpenAiProvider);
        var local = ProviderProfileFixtures.CreateLocalProfile();
        (ProviderProfile Profile, string Field)[] invalidProfiles =
        [
            (hosted with { Version = 2 }, "version"),
            (hosted with { Revision = string.Empty }, "revision"),
            (hosted with { Revision = new string('r', ProviderSettingsConstants.MaximumRevisionLength + 1) }, "revision"),
            (hosted with { Provider = "unknownProvider" }, "provider"),
            (hosted with { Connection = ProviderSettingsConstants.LocalConnection }, "connection"),
            (local with { ApiKey = ProviderProfileFixtures.SentinelApiKey }, "apiKey"),
            (local with { Port = null }, "port"),
            (hosted with { Port = 11_434 }, "port"),
            (hosted with { Model = " provider/model-1" }, "model"),
            (hosted with { Model = "provider\nmodel-1" }, "model"),
            (hosted with { ContextWindowTokens = 0 }, "contextWindowTokens"),
            (hosted with { MaxOutputTokens = 200_001 }, "maxOutputTokens"),
            (hosted with { InputLimitTokens = 200_001 }, "inputLimitTokens"),
            (hosted with { ApiKey = "sk-test SENTINEL-0001" }, "apiKey"),
            (hosted with { ApiKey = new string('k', ProviderSettingsConstants.MaximumApiKeyLength + 1) }, "apiKey"),
        ];

        foreach (var (profile, field) in invalidProfiles)
        {
            var result = ProviderProfileValidator.Validate(profile);

            Assert.True(result.IsFailure);
            var error = Assert.Single(result.Errors);
            Assert.Equal(ErrorType.Validation, error.Type);
            Assert.Equal(ProviderSettingsErrorCode.InvalidProfile, error.Code);
            Assert.Contains($"'{field}'", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("SENTINEL-0001", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("unknownProvider", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("provider/model-1", error.Message, StringComparison.Ordinal);
        }
    }
}
