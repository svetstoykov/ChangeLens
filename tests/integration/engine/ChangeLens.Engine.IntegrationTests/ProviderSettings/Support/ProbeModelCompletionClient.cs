using System.Collections.Concurrent;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings.Support;

/// <summary>
///     Provides a caller-selected completion outcome for provider connection-test integration tests and records every
///     request it receives.
/// </summary>
internal sealed class ProbeModelCompletionClient(
    Func<ModelCompletionRequest, Result<ModelCompletion>> responder) : IModelCompletionClient
{
    private readonly ConcurrentQueue<ModelCompletionRequest> _requests = new();

    /// <summary>Gets every request received, in arrival order.</summary>
    internal IReadOnlyList<ModelCompletionRequest> Requests => this._requests.ToArray();

    /// <inheritdoc />
    public Task<Result<ModelCompletion>> CompleteJsonAsync(
        ModelCompletionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        this._requests.Enqueue(request);
        return Task.FromResult(responder(request));
    }
}
