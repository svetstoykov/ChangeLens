using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers.Support;

/// <summary>
///     Provides caller-selected run file-access outcomes for action-handler integration tests.
/// </summary>
internal sealed class StubRunFileAccessService(
    Func<Guid, Task<Result<IReadOnlyList<RunChangedFile>>>>? list = null,
    Func<Guid, string, RunFileSide, string?, Task<Result<RunFileContent>>>? read = null) : IRunFileAccessService
{
    internal int ListCalls { get; private set; }

    internal List<string?> ReadCitedObjectIds { get; } = [];

    public Task<Result<IReadOnlyList<RunChangedFile>>> ListChangedFilesAsync(Guid runId, CancellationToken cancellationToken)
    {
        this.ListCalls++;
        return list?.Invoke(runId) ?? throw new NotSupportedException("The list operation was not configured.");
    }

    public Task<Result<RunFileContent>> ReadFileAsync(
        Guid runId, string path, RunFileSide side, string? citedObjectId, CancellationToken cancellationToken)
    {
        this.ReadCitedObjectIds.Add(citedObjectId);
        return read?.Invoke(runId, path, side, citedObjectId) ?? throw new NotSupportedException("The read operation was not configured.");
    }
}
