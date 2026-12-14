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
///     Verifies the optional source-ref migration applies to a database written before it and leaves legacy rows
///     readable with no analyzed source.
/// </summary>
public sealed class AddAnalysisSourceRefMigrationTests
{
    private const string PreviousMigration = "20261205174035_AddStructuralAnalysisEvidence";
    private static readonly Guid RunId = Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab");

    /// <summary>Verifies the migration adds a nullable analyzed source reference that legacy rows leave unset.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MigrationAddsNullableSourceRefAndLegacyRowsReadWithoutSource()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var paths = LocalStatePaths.Resolve(temporaryDirectory.DirectoryPath);
        var connectionString = ConnectionString(paths);
        var options = new DbContextOptionsBuilder<ChangeLensLocalStateDbContext>()
            .UseSqlite(connectionString)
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
                "pendingCapture",
                1_000L,
            ],
            TestContext.Current.CancellationToken);

        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        var store = new SqliteAnalysisRunStore(
            context, TimeProvider.System, new StubExcludedUncommittedCounter(), NullLogger<SqliteAnalysisRunStore>.Instance);
        var detail = await store.GetDetailAsync(RunId, TestContext.Current.CancellationToken);
        var sourceRefColumn = await ReadSourceRefColumnAsync(connectionString);

        Assert.True(detail.IsSuccess);
        Assert.Null(detail.Data!.Comparison.Source);
        Assert.Equal(new string('a', 40), detail.Data.Repository.HeadRevision);
        Assert.NotNull(sourceRefColumn);
        Assert.Equal(0, sourceRefColumn.Value.NotNull);
    }

    private static async Task<(string Name, long NotNull)?> ReadSourceRefColumnAsync(string connectionString)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name, \"notnull\" FROM pragma_table_info('analysis_runs') WHERE name = 'source_ref'";
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        if (!await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            return null;
        }

        return (reader.GetString(0), reader.GetInt64(1));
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
