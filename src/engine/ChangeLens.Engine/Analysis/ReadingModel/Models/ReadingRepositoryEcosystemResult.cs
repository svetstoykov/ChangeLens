namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of one detected repository ecosystem.
/// </summary>
/// <param name="Name">The human-readable ecosystem name.</param>
/// <param name="Runtimes">The declared runtime or language versions.</param>
/// <param name="ManifestPaths">The manifest paths read for this ecosystem.</param>
/// <param name="Frameworks">The declared application or UI frameworks.</param>
/// <param name="TestFrameworks">The declared or built-in test frameworks.</param>
/// <param name="NotablePackages">The notable declared package references.</param>
internal sealed record ReadingRepositoryEcosystemResult(
    string Name,
    IReadOnlyList<string> Runtimes,
    IReadOnlyList<string> ManifestPaths,
    IReadOnlyList<string> Frameworks,
    IReadOnlyList<string> TestFrameworks,
    IReadOnlyList<string> NotablePackages);
