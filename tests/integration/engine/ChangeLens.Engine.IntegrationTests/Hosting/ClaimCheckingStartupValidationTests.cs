using ChangeLens.Core.Analysis.ClaimChecking.Constants;
using ChangeLens.Core.Analysis.ClaimChecking.Interfaces;
using ChangeLens.Core.Analysis.ClaimChecking.Models;
using ChangeLens.Core.Analysis.ClaimChecking.Services;
using ChangeLens.Core.Analysis.Publication.Interfaces;
using ChangeLens.Engine.Hosting.Helpers;
using ChangeLens.Engine.IntegrationTests.Hosting.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Hosting;

/// <summary>Verifies claim-checking composition and startup validation invariants.</summary>
public sealed class ClaimCheckingStartupValidationTests
{
    /// <summary>Verifies an enabled checker composes with the model-backed adapter.</summary>
    [Fact]
    public async Task EnabledCheckerStartsWithTheModelAdapter()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var builder = EngineTestHostBuilder.CreateComposed(
            temporaryDirectory.DirectoryPath,
            new Dictionary<string, string?>
            {
                [ClaimCheckingConfigurationConstants.EnabledKey] = "true",
            });

        EngineStartupValidator.Validate(builder.Services);
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();

        Assert.True(scope.ServiceProvider.GetRequiredService<ClaimCheckingOptions>().Enabled);
        Assert.IsType<ModelClaimChecker>(scope.ServiceProvider.GetRequiredService<IClaimChecker>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPublicationService>());
    }

    /// <summary>Verifies an enabled checker with a non-positive attempt limit is rejected at startup.</summary>
    [Fact]
    public void EnabledCheckerWithNonPositiveLimitIsRejected()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new ClaimCheckingOptions { Enabled = true, Attempts = 0 });
        services.AddScoped<IClaimChecker, ModelClaimChecker>();

        var exception = Assert.Throws<InvalidOperationException>(() => EngineStartupValidator.Validate(services));

        Assert.Contains("must all be positive", exception.Message, StringComparison.Ordinal);
    }
}
