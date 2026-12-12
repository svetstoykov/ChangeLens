using System.Collections.Concurrent;
using ChangeLens.Core.Analysis.RelatedTests.Interfaces;
using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Engine.IntegrationTests.Analysis.Pipeline.Support;

/// <summary>Records structural diagnostics from the real services used during a pipeline run.</summary>
/// <remarks>The test reads the captured diagnostics after the engine publishes its terminal state.</remarks>
/// <param name="symbols">The production symbol index.</param>
/// <param name="relatedTests">The production related-test discovery service.</param>
/// <param name="symbolDiagnostics">The first successful lookup diagnostics for each observed path.</param>
/// <param name="discoveries">The successful discovery results.</param>
internal sealed class StructuralPipelineObservations(
    ISymbolIndexService symbols,
    IRelatedTestDiscoveryService relatedTests,
    ConcurrentDictionary<string, SymbolIndexDiagnostics> symbolDiagnostics,
    ConcurrentQueue<RelatedTestDiscovery> discoveries) : ISymbolIndexService, IRelatedTestDiscoveryService
{
    /// <inheritdoc />
    public async Task<Result<EnclosingSymbolResult>> FindEnclosingAsync(
        string canonicalPath, SnapshotManifest snapshot, SymbolCitation citation, CancellationToken cancellationToken)
    {
        var result = await symbols.FindEnclosingAsync(canonicalPath, snapshot, citation, cancellationToken);
        if (result.IsSuccess)
        {
            symbolDiagnostics.TryAdd(citation.Path, result.Data!.Diagnostics);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<Result<RelatedTestDiscovery>> DiscoverAsync(
        string canonicalPath, SnapshotManifest snapshot, CancellationToken cancellationToken)
    {
        var result = await relatedTests.DiscoverAsync(canonicalPath, snapshot, cancellationToken);
        if (result.IsSuccess)
        {
            discoveries.Enqueue(result.Data!);
        }

        return result;
    }
}
