using ChangeLens.Core.Analysis.Snapshots.Models;

namespace ChangeLens.Core.AnalysisRuns.Models;

/// <summary>
///     Represents the repository location and frozen manifest of one completed run.
/// </summary>
/// <param name="CanonicalPath">The canonical repository root path. Cannot be <see langword="null" />.</param>
/// <param name="Manifest">The frozen snapshot manifest. Cannot be <see langword="null" />.</param>
internal sealed record RunFileSnapshot(string CanonicalPath, SnapshotManifest Manifest);
