namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of the detected repository stack profile.
/// </summary>
/// <param name="Ecosystems">The detected ecosystems in stable order.</param>
/// <param name="Markers">The detected container and CI marker paths in stable order.</param>
internal sealed record ReadingRepositoryProfileResult(
    IReadOnlyList<ReadingRepositoryEcosystemResult> Ecosystems,
    IReadOnlyList<string> Markers);
