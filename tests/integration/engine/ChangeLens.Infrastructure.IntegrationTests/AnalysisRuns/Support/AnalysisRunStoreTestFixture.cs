using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Infrastructure.AnalysisRuns.Persistence.Entities;
using ChangeLens.Infrastructure.AnalysisRuns.Services;
using ChangeLens.Infrastructure.LocalState.Models;
using ChangeLens.Infrastructure.LocalState.Persistence.Entities;
using ChangeLens.Infrastructure.LocalState.Persistence;
using ChangeLens.Infrastructure.LocalState.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;

/// <summary>
///     Prepares an isolated, migrated local-state SQLite database with one seeded repository and a ready
///     <see cref="SqliteAnalysisRunStore" /> for analysis-run store integration tests.
/// </summary>
internal sealed class AnalysisRunStoreTestFixture : IAsyncDisposable
{
    internal const string DefaultCanonicalPath = "/repository";

    private readonly TemporaryDirectory _temporaryDirectory;
    private readonly LocalStatePaths _paths;

    private AnalysisRunStoreTestFixture(
        TemporaryDirectory temporaryDirectory,
        LocalStatePaths paths,
        ChangeLensLocalStateDbContext context,
        IExcludedUncommittedCounter excludedUncommittedCounter)
    {
        this._temporaryDirectory = temporaryDirectory;
        this._paths = paths;
        this.Context = context;
        this.ExcludedUncommittedCounter = excludedUncommittedCounter;
        this.Store = new SqliteAnalysisRunStore(
            context, TimeProvider.System, excludedUncommittedCounter, NullLogger<SqliteAnalysisRunStore>.Instance);
    }

    /// <summary>
    ///     Gets the store under test.
    /// </summary>
    public SqliteAnalysisRunStore Store { get; }

    /// <summary>
    ///     Gets the finish-time excluded-lineage counter supplied to the store.
    /// </summary>
    internal IExcludedUncommittedCounter ExcludedUncommittedCounter { get; }

    internal ChangeLensLocalStateDbContext Context { get; }

    /// <summary>
    ///     Creates an independent local-state context and store bound to the same SQLite database file.
    /// </summary>
    /// <param name="logger">An optional logger for the store instance.</param>
    /// <param name="excludedUncommittedCounter">An optional finish-time excluded-lineage counter.</param>
    /// <returns>The independent context and store pair.</returns>
    public (ChangeLensLocalStateDbContext Context, SqliteAnalysisRunStore Store) CreateIndependentStore(
        ILogger<SqliteAnalysisRunStore>? logger = null,
        IExcludedUncommittedCounter? excludedUncommittedCounter = null)
    {
        var context = CreateContext(this._paths);
        var store = new SqliteAnalysisRunStore(
            context,
            TimeProvider.System,
            excludedUncommittedCounter ?? new StubExcludedUncommittedCounter(),
            logger ?? NullLogger<SqliteAnalysisRunStore>.Instance);
        return (context, store);
    }

    /// <summary>
    ///     Asynchronously seeds one repository row at the given canonical path and returns its identifier.
    /// </summary>
    /// <param name="canonicalPath">The canonical repository path. Cannot be <see langword="null" />.</param>
    /// <returns>A task whose result contains the seeded repository identifier.</returns>
    public async Task<Guid> SeedRepositoryAsync(string canonicalPath)
    {
        var repository = new RepositoryLocalState
        {
            RepositoryId = Guid.NewGuid(),
            CanonicalPath = canonicalPath,
            CanonicalPathKey = canonicalPath,
            DisplayName = "change_lens",
            LastOpenedAtUnixMilliseconds = 1_000,
        };
        this.Context.Repositories.Add(repository);
        await this.Context.SaveChangesAsync(CancellationToken.None);
        return repository.RepositoryId;
    }

    /// <summary>
    ///     Builds a valid <see cref="AnalysisRunAcceptance" /> for the seeded default repository, unless
    ///     <paramref name="canonicalPath" /> selects a different seeded repository.
    /// </summary>
    /// <param name="canonicalPath">
    ///     The canonical path of the seeded repository, or <see langword="null" /> to use the default repository.
    /// </param>
    /// <param name="requestedAtUnixMilliseconds">The acceptance timestamp.</param>
    /// <param name="sourceReference">The optional analyzed source reference.</param>
    /// <returns>A valid acceptance request.</returns>
    public AnalysisRunAcceptance Acceptance(
        string? canonicalPath = null,
        long requestedAtUnixMilliseconds = 1_000,
        string? sourceReference = null) =>
        new(
            canonicalPath ?? DefaultCanonicalPath,
            "change_lens",
            canonicalPath ?? DefaultCanonicalPath,
            "head-revision",
            "main",
            "target-revision",
            "freshness-token",
            null,
            requestedAtUnixMilliseconds,
            sourceReference);

    /// <summary>
    ///     Asynchronously reads one persisted run entity directly, for row-level assertions.
    /// </summary>
    /// <param name="runId">The run identifier.</param>
    /// <returns>A task whose result contains the persisted run entity.</returns>
    public async Task<AnalysisRunEntity> GetRunAsync(Guid runId) =>
        await this.Context.AnalysisRuns.AsNoTracking().SingleAsync(run => run.RunId == runId, CancellationToken.None);

    /// <summary>
    ///     Asynchronously reads one persisted run step entity directly, for row-level assertions.
    /// </summary>
    /// <param name="runId">The owning run identifier.</param>
    /// <param name="stepId">The stable step identifier. Cannot be <see langword="null" />.</param>
    /// <returns>A task whose result contains the persisted step entity.</returns>
    public async Task<AnalysisRunStepEntity> GetStepAsync(Guid runId, string stepId) =>
        await this.Context.AnalysisRunSteps
            .AsNoTracking()
            .SingleAsync(step => step.RunId == runId && step.StepId == stepId, CancellationToken.None);

    /// <summary>
    ///     Asynchronously accepts a run for the seeded default repository and returns its identifier.
    /// </summary>
    /// <param name="sourceReference">The optional analyzed source reference.</param>
    /// <returns>A task whose result contains the accepted run identifier.</returns>
    public async Task<Guid> CreateAcceptedRunAsync(string? sourceReference = null)
    {
        var outcome = await this.Store.CreateOrReturnActiveAsync(
            this.Acceptance(sourceReference: sourceReference),
            CancellationToken.None);
        return outcome.Data!.RunId!.Value;
    }

    /// <summary>Asynchronously accepts a run and advances it to <see cref="AnalysisRunState.Capturing" />.</summary>
    /// <param name="sourceReference">The optional analyzed source reference.</param>
    /// <returns>A task whose result contains the taken run identifier.</returns>
    public async Task<Guid> CreateCapturingRunAsync(string? sourceReference = null)
    {
        await this.CreateAcceptedRunAsync(sourceReference);
        var taken = await this.Store.TakeNextPendingAsync(CancellationToken.None);
        return taken.Data!.Value;
    }

    /// <summary>Builds a capture whose header matches the accepted identity of the seeded default repository.</summary>
    /// <param name="runId">The run the capture belongs to.</param>
    /// <param name="entryCount">The number of synthetic manifest entries.</param>
    /// <param name="excludedTotal">The excluded distinct uncommitted lineage total.</param>
    /// <param name="sourceReference">The optional analyzed source reference.</param>
    /// <returns>A capture ready to commit.</returns>
    public SnapshotCapture Capture(
        Guid runId,
        int entryCount,
        int excludedTotal,
        string? sourceReference = null)
    {
        var entries = Enumerable.Range(0, entryCount)
            .Select(index => new SnapshotManifestEntry($"file-{index}.txt", null, SnapshotChangeCategory.Modified, "100644",
                "100644", new string('a', 40), new string('c', 40)))
            .ToArray();
        var manifest = new SnapshotManifest(Guid.NewGuid(), new string('d', 64), DefaultCanonicalPath, "main",
            "target-revision", "head-revision", new string('e', 40), entries, sourceReference);
        return new SnapshotCapture(manifest, new ExcludedUncommittedCounts(excludedTotal, excludedTotal, 0, 0, 0));
    }

    /// <summary>Asynchronously reads the persisted manifest entries for one run.</summary>
    /// <param name="runId">The owning run identifier.</param>
    /// <returns>A task whose result contains the persisted entries.</returns>
    public async Task<List<SnapshotManifestEntryEntity>> GetManifestEntriesAsync(Guid runId) =>
        await this.Context.SnapshotManifestEntries.AsNoTracking().Where(entry => entry.RunId == runId)
            .ToListAsync(CancellationToken.None);

    /// <summary>
    ///     Asynchronously disposes the local-state context and deletes the temporary directory.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await this.Context.DisposeAsync();
        this._temporaryDirectory.Dispose();
    }

    /// <summary>
    ///     Asynchronously creates a migrated fixture with one repository seeded at <see cref="DefaultCanonicalPath" />.
    /// </summary>
    /// <param name="excludedUncommittedCounter">An optional finish-time excluded-lineage counter.</param>
    /// <returns>A task whose result contains the ready fixture.</returns>
    public static async Task<AnalysisRunStoreTestFixture> CreateAsync(
        IExcludedUncommittedCounter? excludedUncommittedCounter = null)
    {
        var temporaryDirectory = new TemporaryDirectory();
        var paths = LocalStatePaths.Resolve(temporaryDirectory.DirectoryPath);
        var context = CreateContext(paths);
        var initializer = new SqliteLocalStateInitializer(context, paths, NullLogger<SqliteLocalStateInitializer>.Instance);
        var initializeResult = await initializer.InitializeAsync(CancellationToken.None);
        if (!initializeResult.IsSuccess)
        {
            throw new InvalidOperationException("Failed to initialize the local-state database for a test fixture.");
        }

        var fixture = new AnalysisRunStoreTestFixture(
            temporaryDirectory, paths, context, excludedUncommittedCounter ?? new StubExcludedUncommittedCounter());
        await fixture.SeedRepositoryAsync(DefaultCanonicalPath);
        return fixture;
    }

    private static ChangeLensLocalStateDbContext CreateContext(LocalStatePaths paths)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = paths.DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            DefaultTimeout = 5,
            ForeignKeys = true,
        }.ToString();
        var options = new DbContextOptionsBuilder<ChangeLensLocalStateDbContext>().UseSqlite(connectionString).Options;
        return new ChangeLensLocalStateDbContext(options);
    }
}
