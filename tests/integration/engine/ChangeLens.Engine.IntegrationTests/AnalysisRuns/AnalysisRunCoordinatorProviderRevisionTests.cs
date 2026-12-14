using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Repositories.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Services;
using ChangeLens.Engine.Hosting.Models;
using ChangeLens.Engine.IntegrationTests.AnalysisRuns.Support;
using ChangeLens.Engine.IntegrationTests.Comparisons.Handlers.Support;
using ChangeLens.Infrastructure.Repositories.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies desktop provider-revision checks and per-run pinning in the analysis-run coordinator.
/// </summary>
public sealed class AnalysisRunCoordinatorProviderRevisionTests
{
    private const string Revision = "rev-local-0123456789";

    /// <summary>Verifies an absent profile refuses a desktop start before a run is created.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopStartWithAbsentProfileReturnsNotConfiguredWithoutCreatingARun()
    {
        var createCalls = 0;
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(create: (_, _) =>
            {
                createCalls++;
                return Task.FromResult(Result.Success(AcceptedOutcome()));
            }),
            new StubProviderProfileStore(new ProviderProfileState(ProviderProfileStateKind.Absent)),
            new ProviderProfilePin(),
            isDesktop: true);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, Revision,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.NotConfigured, outcome.Errors[0].Code);
        Assert.Equal(0, createCalls);
    }

    /// <summary>Verifies an unreadable profile refuses a desktop start before a run is created.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopStartWithUnreadableProfileReturnsUnreadable()
    {
        var createCalls = 0;
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(create: (_, _) =>
            {
                createCalls++;
                return Task.FromResult(Result.Success(AcceptedOutcome()));
            }),
            new StubProviderProfileStore(new ProviderProfileState(
                ProviderProfileStateKind.Unreadable,
                RecoveryRevision: new string('a', 64))),
            new ProviderProfilePin(),
            isDesktop: true);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, Revision,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.Unreadable, outcome.Errors[0].Code);
        Assert.Equal(0, createCalls);
    }

    /// <summary>Verifies a profile-store failure refuses a desktop start before a run is created.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopStartWithStorageFailureReturnsStorageFailed()
    {
        var createCalls = 0;
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(create: (_, _) =>
            {
                createCalls++;
                return Task.FromResult(Result.Success(AcceptedOutcome()));
            }),
            new StubProviderProfileStore(
                readFailure: OperationError.ExternalDependencyFailure(
                    "The provider profile file could not be accessed.",
                    ProviderSettingsErrorCode.StorageFailed)),
            new ProviderProfilePin(),
            isDesktop: true);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, Revision,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.StorageFailed, outcome.Errors[0].Code);
        Assert.Equal(0, createCalls);
    }

    /// <summary>Verifies a stale revision, including an omitted one, refuses a desktop start before a run is created.</summary>
    /// <param name="providerRevision">The revision supplied by the caller.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("rev-local-stale-012345")]
    [InlineData(null)]
    public async Task DesktopStartWithStaleRevisionReturnsStaleRevisionWithoutCreatingARun(string? providerRevision)
    {
        var createCalls = 0;
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(create: (_, _) =>
            {
                createCalls++;
                return Task.FromResult(Result.Success(AcceptedOutcome()));
            }),
            new StubProviderProfileStore(ConfiguredState()),
            new ProviderProfilePin(),
            isDesktop: true);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, providerRevision,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsFailure);
        Assert.Equal(ProviderSettingsErrorCode.StaleRevision, outcome.Errors[0].Code);
        Assert.Equal(0, createCalls);
    }

    /// <summary>Verifies an accepted desktop start pins the accepted revision.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopStartPinsTheAcceptedRevision()
    {
        var pin = new ProviderProfilePin();
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(
                create: (_, _) => Task.FromResult(Result.Success(AcceptedOutcome())),
                hasActiveOrPending: _ => Task.FromResult(Result.Success(false))),
            new StubProviderProfileStore(ConfiguredState()),
            pin,
            isDesktop: true);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, Revision,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsSuccess);
        Assert.Equal(Revision, pin.Revision);
    }

    /// <summary>Verifies a queued start cannot replace a revision pinned by outstanding work.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task QueuedDesktopStartKeepsTheExistingPinnedRevision()
    {
        var pin = new ProviderProfilePin();
        pin.Pin("rev-local-pinned-012345");
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(
                create: (_, _) => Task.FromResult(Result.Success(AcceptedOutcome())),
                hasActiveOrPending: _ => Task.FromResult(Result.Success(true))),
            new StubProviderProfileStore(ConfiguredState()),
            pin,
            isDesktop: true);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, Revision,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsSuccess);
        Assert.Equal("rev-local-pinned-012345", pin.Revision);
    }

    /// <summary>Verifies a start replaces the pin once no active work remains.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DesktopStartReplacesThePinWhenNoActiveWorkRemains()
    {
        var pin = new ProviderProfilePin();
        pin.Pin("rev-local-pinned-012345");
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(
                create: (_, _) => Task.FromResult(Result.Success(AcceptedOutcome())),
                hasActiveOrPending: _ => Task.FromResult(Result.Success(false))),
            new StubProviderProfileStore(ConfiguredState()),
            pin,
            isDesktop: true);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, Revision,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsSuccess);
        Assert.Equal(Revision, pin.Revision);
    }

    /// <summary>Verifies the standalone host ignores the optional revision and never reads the profile store.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task StandaloneStartIgnoresProviderRevision()
    {
        var pin = new ProviderProfilePin();
        var coordinator = CreateCoordinator(
            new StubAnalysisRunStore(create: (_, _) => Task.FromResult(Result.Success(AcceptedOutcome()))),
            new StubProviderProfileStore(
                readFailure: OperationError.ExternalDependencyFailure(
                    "The provider profile file could not be accessed.",
                    ProviderSettingsErrorCode.StorageFailed)),
            pin,
            isDesktop: false);

        var outcome = await coordinator.StartAsync(
            "/repository", "refs/heads/main", null, new string('0', 64), null, null,
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsSuccess);
        Assert.Null(pin.Revision);
    }

    private static ProviderProfileState ConfiguredState() => new(
        ProviderProfileStateKind.Configured,
        new ProviderProfile(
            ProviderSettingsConstants.CurrentVersion,
            Revision,
            ProviderSettingsConstants.LocalProvider,
            ProviderSettingsConstants.LocalConnection,
            "qwen2.5-coder",
            128_000,
            8_192,
            Port: 11434));

    private static AnalysisStartOutcome AcceptedOutcome() => new(
        AnalysisStartOutcomeKind.Accepted,
        Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab"),
        42,
        null);

    private static AnalysisRunCoordinator CreateCoordinator(
        StubAnalysisRunStore store,
        StubProviderProfileStore providerStore,
        ProviderProfilePin pin,
        bool isDesktop) => new(
        store,
        new StubGitComparisonFreshnessChecker(CreateCurrentFreshness()),
        new PhysicalRepositoryPathResolver(),
        new CanonicalRepositoryPathKeyProvider(),
        new AnalysisProcessorControl(),
        providerStore,
        pin,
        new EngineLaunchMode(isDesktop),
        TimeProvider.System,
        NullLogger<AnalysisRunCoordinator>.Instance);

    private static ComparisonFreshnessCheck CreateCurrentFreshness() => new(
        ComparisonFreshnessState.Current,
        new RepositoryDescriptor(
            "change_lens",
            "/repository",
            new BranchRepositoryHead("main", "0123456789abcdef0123456789abcdef01234567")),
        "89abcdef0123456789abcdef0123456789abcdef");
}
