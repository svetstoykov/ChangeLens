using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Comparisons.Services;
using ChangeLens.Core.Git.Services;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Services;
using ChangeLens.Engine.Hosting.Models;
using ChangeLens.Engine.IntegrationTests.AnalysisRuns.Support;
using ChangeLens.Infrastructure.Git.Services;
using ChangeLens.Infrastructure.Repositories.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies history freshness resolution against a real temporary Git repository.
/// </summary>
public sealed class AnalysisRunHistoryFreshnessTests
{
    /// <summary>
    ///     Verifies that a freshly completed run is current, a working-tree edit makes it stale, and deleting its
    ///     target ref reports unknown without dropping the entry.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task HistoryResolvesCurrentStaleAndUnknownAgainstARealRepository()
    {
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("topic");
        var cancellationToken = TestContext.Current.CancellationToken;
        var runner = new GitCliCommandRunner();
        var inspector = new GitRepositoryInspector(
            runner, new PhysicalRepositoryPathResolver(), NullLogger<GitRepositoryInspector>.Instance);
        var preparer = new GitComparisonPreparer(
            inspector,
            new GitComparisonTargetDiscovery(inspector, runner, NullLogger<GitComparisonTargetDiscovery>.Instance),
            runner,
            new ComparisonFileSummaryComposer(),
            NullLogger<GitComparisonPreparer>.Instance);
        var prepared = await preparer.PrepareAsync(repository.RootPath, "refs/heads/topic", null, cancellationToken);
        Assert.True(prepared.IsSuccess);
        var runRecord = CreateHistoryRecord(
            prepared.Data!.Target.FullName,
            prepared.Data.FreshnessToken);
        var coordinator = new AnalysisRunCoordinator(
            new StubAnalysisRunStore(getHistory: (_, _) => Task.FromResult(
                Result.Success<IReadOnlyList<AnalysisRunHistoryRecord>>([runRecord]))),
            new GitComparisonFreshnessChecker(
                inspector,
                new GitComparisonTargetDiscovery(inspector, runner, NullLogger<GitComparisonTargetDiscovery>.Instance),
                runner,
                NullLogger<GitComparisonFreshnessChecker>.Instance),
            new PhysicalRepositoryPathResolver(),
            new CanonicalRepositoryPathKeyProvider(),
            new AnalysisProcessorControl(),
            new StubProviderProfileStore(),
            new ProviderProfilePin(),
            new EngineLaunchMode(false),
            TimeProvider.System,
            NullLogger<AnalysisRunCoordinator>.Instance);

        var current = await coordinator.GetHistoryAsync(repository.RootPath, cancellationToken);
        Assert.True(current.IsSuccess);
        Assert.Equal(AnalysisRunFreshness.Current, Assert.Single(current.Data!).Freshness);

        repository.WriteFile("fixture.txt", "working-tree edit\n");
        var stale = await coordinator.GetHistoryAsync(repository.RootPath, cancellationToken);
        Assert.True(stale.IsSuccess);
        Assert.Equal(AnalysisRunFreshness.Stale, Assert.Single(stale.Data!).Freshness);

        var deletion = TemporaryGitRepository.RunGit(
            ["-C", repository.RootPath, "update-ref", "-d", "refs/heads/topic"]);
        Assert.Equal(0, deletion.ExitCode);
        var unknown = await coordinator.GetHistoryAsync(repository.RootPath, cancellationToken);
        Assert.True(unknown.IsSuccess);
        Assert.Equal(AnalysisRunFreshness.Unknown, Assert.Single(unknown.Data!).Freshness);
    }

    private static AnalysisRunHistoryRecord CreateHistoryRecord(string target, string freshnessToken) =>
        new(
            Guid.NewGuid(),
            1_000,
            2_000,
            AnalysisRunState.Completed,
            target,
            null,
            null,
            null,
            0,
            freshnessToken);
}
