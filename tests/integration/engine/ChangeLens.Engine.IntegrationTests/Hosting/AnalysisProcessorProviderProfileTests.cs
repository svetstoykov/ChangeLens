using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Engine.AnalysisRuns.Interfaces;
using ChangeLens.Engine.IntegrationTests.Hosting.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Hosting;

/// <summary>
///     Verifies the analysis processor resolves the desktop provider profile once per run and refuses a changed profile
///     before the pipeline starts.
/// </summary>
public sealed class AnalysisProcessorProviderProfileTests
{
    private const string Revision = "rev-local-0123456789";

    /// <summary>Verifies a matching pinned profile lets the run reach the pipeline.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MatchingPinnedProfileStartsThePipeline()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await EngineHostTestFixture.CreateDesktopAsync(
            (_, _, _) =>
            {
                started.TrySetResult();
                return Task.CompletedTask;
            });
        await fixture.Host.StartAsync(TestContext.Current.CancellationToken);
        await WriteProfileAsync(fixture, Revision);
        Pin(fixture, Revision);
        var runId = await fixture.AcceptRunWithoutSignalingAsync();

        fixture.SignalPendingWork();

        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        var detail = await fixture.PollOnceAsync(runId);
        Assert.Null(detail.Terminal);
        await fixture.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Verifies a profile changed after acceptance fails the run before the pipeline starts.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ChangedProfileFailsTheRunBeforeThePipeline()
    {
        var started = false;
        await using var fixture = await EngineHostTestFixture.CreateDesktopAsync(
            (_, _, _) =>
            {
                started = true;
                return Task.CompletedTask;
            });
        await fixture.Host.StartAsync(TestContext.Current.CancellationToken);
        await WriteProfileAsync(fixture, Revision);
        Pin(fixture, Revision);
        var runId = await fixture.AcceptRunWithoutSignalingAsync();
        await WriteProfileAsync(fixture, "rev-local-changed-0123");

        fixture.SignalPendingWork();

        var detail = await fixture.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(5));
        Assert.Equal(AnalysisRunState.Failed, detail.State);
        Assert.Equal(ProviderSettingsErrorCode.Changed, detail.Terminal!.FailureCode);
        Assert.False(started);
        await fixture.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Verifies an absent profile fails the run before the pipeline starts.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AbsentProfileFailsTheRunBeforeThePipeline()
    {
        var started = false;
        await using var fixture = await EngineHostTestFixture.CreateDesktopAsync(
            (_, _, _) =>
            {
                started = true;
                return Task.CompletedTask;
            });
        await fixture.Host.StartAsync(TestContext.Current.CancellationToken);
        Pin(fixture, Revision);
        var runId = await fixture.AcceptRunWithoutSignalingAsync();

        fixture.SignalPendingWork();

        var detail = await fixture.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(5));
        Assert.Equal(AnalysisRunState.Failed, detail.State);
        Assert.Equal(ProviderSettingsErrorCode.Changed, detail.Terminal!.FailureCode);
        Assert.False(started);
        await fixture.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Verifies an unreadable profile fails the run before the pipeline starts.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnreadableProfileFailsTheRunBeforeThePipeline()
    {
        var started = false;
        await using var fixture = await EngineHostTestFixture.CreateDesktopAsync(
            (_, _, _) =>
            {
                started = true;
                return Task.CompletedTask;
            });
        await fixture.Host.StartAsync(TestContext.Current.CancellationToken);
        var profilePath = Path.Combine(
            fixture.LocalStateDirectory,
            ChangeLens.Infrastructure.ProviderSettings.Constants.ProviderSettingsStoreConstants.ProfileFileName);
        await File.WriteAllTextAsync(profilePath, "not a profile", TestContext.Current.CancellationToken);
        Pin(fixture, Revision);
        var runId = await fixture.AcceptRunWithoutSignalingAsync();

        fixture.SignalPendingWork();

        var detail = await fixture.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(5));
        Assert.Equal(AnalysisRunState.Failed, detail.State);
        Assert.Equal(ProviderSettingsErrorCode.Changed, detail.Terminal!.FailureCode);
        Assert.False(started);
        await fixture.StopAsync(TestContext.Current.CancellationToken);
    }

    private static async Task WriteProfileAsync(EngineHostTestFixture fixture, string revision)
    {
        await using var scope = fixture.Host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IProviderProfileStore>();
        var profile = new ProviderProfile(
            ProviderSettingsConstants.CurrentVersion,
            revision,
            ProviderSettingsConstants.LocalProvider,
            ProviderSettingsConstants.LocalConnection,
            "qwen2.5-coder",
            128_000,
            8_192,
            Port: 11434);
        var write = await store.WriteAsync(profile, TestContext.Current.CancellationToken);
        Assert.True(write.IsSuccess);
    }

    private static void Pin(EngineHostTestFixture fixture, string revision) =>
        fixture.Host.Services.GetRequiredService<IProviderProfilePin>().Pin(revision);
}
