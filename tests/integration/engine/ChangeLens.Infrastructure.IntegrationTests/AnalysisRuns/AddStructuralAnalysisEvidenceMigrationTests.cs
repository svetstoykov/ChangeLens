using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Infrastructure.AnalysisRuns.Services;
using ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;
using ChangeLens.Infrastructure.LocalState.Models;
using ChangeLens.Infrastructure.LocalState.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns;

/// <summary>
///     Verifies the structural-evidence migration applies to a database written before it and preserves legacy active
///     rows that startup recovery then interrupts.
/// </summary>
public sealed class AddStructuralAnalysisEvidenceMigrationTests
{
    private const string PreviousMigration = "20260922064930_AddAnalysisReadingProjection";
    private static readonly Guid RunId = Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab");

    /// <summary>Verifies the latest migration rebuilds an existing table and leaves legacy rows readable.</summary>
    /// <param name="legacyState">The legacy active state literal stored before the migration.</param>
    /// <param name="expectedState">The analysis run state the legacy literal maps to.</param>
    /// <param name="expectedStage">The analysis stage the legacy step literal maps to.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("discovering", AnalysisRunState.CollectingEvidence, AnalysisStage.CollectingEvidence)]
    [InlineData("collecting", AnalysisRunState.AssemblingStory, AnalysisStage.AssemblingStory)]
    [InlineData("persisting", AnalysisRunState.ValidatingAndPublishing, AnalysisStage.ValidatingAndPublishing)]
    public async Task MigrationAppliesToExistingDatabaseAndKeepsLegacyStateReadable(
        string legacyState,
        AnalysisRunState expectedState,
        AnalysisStage expectedStage)
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var paths = LocalStatePaths.Resolve(temporaryDirectory.DirectoryPath);
        var options = new DbContextOptionsBuilder<ChangeLensLocalStateDbContext>()
            .UseSqlite(ConnectionString(paths))
            .Options;
        await using var context = new ChangeLensLocalStateDbContext(options);

        await context.Database.MigrateAsync(PreviousMigration, TestContext.Current.CancellationToken);
        await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO analysis_runs
                (run_id, repository_id, repository_display_name, canonical_repository_path, canonical_repository_path_key,
                 head_revision, target, target_revision, freshness_token, state, requested_at_unix_ms)
            VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, {9}, {10})
            """,
            [
                RunId.ToString(),
                Guid.Parse("5298a1b2-3c4d-4e5f-8a9b-0123456789ab").ToString(),
                "change_lens",
                "/projects/change_lens",
                "/projects/change_lens",
                new string('a', 40),
                "refs/heads/main",
                new string('b', 40),
                new string('c', 64),
                legacyState,
                1_000L,
            ],
            TestContext.Current.CancellationToken);
        await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO analysis_run_steps
                (run_id, step_id, producer, capability, step_order, stage, state)
            VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6})
            """,
            [
                RunId.ToString(),
                "step-1",
                "engine",
                "structural",
                0,
                legacyState,
                "succeeded",
            ],
            TestContext.Current.CancellationToken);

        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        var store = new SqliteAnalysisRunStore(
            context, TimeProvider.System, new StubExcludedUncommittedCounter(), NullLogger<SqliteAnalysisRunStore>.Instance);
        var detail = await store.GetDetailAsync(RunId, TestContext.Current.CancellationToken);
        var interrupted = await store.InterruptActiveRunsAsync(2_000, TestContext.Current.CancellationToken);
        var row = await context.AnalysisRuns.AsNoTracking().SingleAsync(
            run => run.RunId == RunId, TestContext.Current.CancellationToken);
        var step = await context.AnalysisRunSteps.AsNoTracking().SingleAsync(
            step => step.RunId == RunId, TestContext.Current.CancellationToken);

        Assert.True(detail.IsSuccess);
        Assert.Equal(expectedState, detail.Data!.State);
        Assert.Equal(expectedStage, step.Stage);
        Assert.Equal(1, interrupted.Data);
        Assert.Equal(AnalysisRunState.Interrupted, row.State);
    }

    private static string ConnectionString(LocalStatePaths paths) =>
        new SqliteConnectionStringBuilder
        {
            DataSource = paths.DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            DefaultTimeout = 5,
            ForeignKeys = true,
        }.ToString();
}
