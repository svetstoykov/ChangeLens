using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Interfaces;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers.Support;

/// <summary>
///     Provides caller-selected analysis coordinator outcomes for action-handler integration tests.
/// </summary>
internal sealed class StubAnalysisRunCoordinator(
    Func<string?, string?, string?, string?, string?, string?, CancellationToken, Task<Result<AnalysisStartOutcome>>>? start = null,
    Func<string?, CancellationToken, Task<Result<AnalysisRunDetail?>>>? getActive = null,
    Func<string?, CancellationToken, Task<Result<AnalysisRunReference?>>>? getLastCompleted = null,
    Func<Guid, CancellationToken, Task<Result<AnalysisRunDetail>>>? pollRun = null,
    Func<Guid, CancellationToken, Task<Result>>? cancel = null,
    Func<Guid, CancellationToken, Task<Result<AnalysisReadingProjection?>>>? readingProjection = null,
    Func<string?, CancellationToken, Task<Result<IReadOnlyList<AnalysisRunHistoryEntry>>>>? history = null,
    Func<Guid, CancellationToken, Task<Result>>? deleteRun = null) : IAnalysisRunCoordinator
{
    internal bool PollCalled { get; private set; }

    public Task<Result<AnalysisStartOutcome>> StartAsync(
        string? path,
        string? target,
        string? source,
        string? freshnessToken,
        string? changeContext,
        string? providerRevision,
        CancellationToken cancellationToken) =>
        start?.Invoke(path, target, source, freshnessToken, changeContext, providerRevision, cancellationToken)
        ?? throw new NotSupportedException("The start operation was not configured.");

    public Task<Result<AnalysisRunDetail?>> GetActiveAsync(string? path, CancellationToken cancellationToken) =>
        getActive?.Invoke(path, cancellationToken)
        ?? throw new NotSupportedException("The active-run operation was not configured.");

    public Task<Result<AnalysisRunReference?>> GetLastCompletedAsync(string? path, CancellationToken cancellationToken) =>
        getLastCompleted?.Invoke(path, cancellationToken)
        ?? throw new NotSupportedException("The last-completed-run operation was not configured.");

    public Task<Result<AnalysisRunDetail>> PollRunAsync(Guid runId, CancellationToken cancellationToken)
    {
        this.PollCalled = true;
        return pollRun?.Invoke(runId, cancellationToken)
            ?? throw new NotSupportedException("The poll operation was not configured.");
    }

    public Task<Result<IReadOnlyList<AnalysisRunHistoryEntry>>> GetHistoryAsync(string? path, CancellationToken cancellationToken) =>
        history?.Invoke(path, cancellationToken)
        ?? throw new NotSupportedException("The history operation was not configured.");

    public Task<Result> DeleteRunAsync(Guid runId, CancellationToken cancellationToken) =>
        deleteRun?.Invoke(runId, cancellationToken)
        ?? throw new NotSupportedException("The delete operation was not configured.");

    public Task<Result<AnalysisReadingProjection?>> GetReadingProjectionAsync(Guid runId, CancellationToken cancellationToken) =>
        readingProjection?.Invoke(runId, cancellationToken)
        ?? Task.FromResult(Result.Success<AnalysisReadingProjection?>(null));

    public Task<Result> CancelAsync(Guid runId, CancellationToken cancellationToken) =>
        cancel?.Invoke(runId, cancellationToken)
        ?? throw new NotSupportedException("The cancel operation was not configured.");
}
