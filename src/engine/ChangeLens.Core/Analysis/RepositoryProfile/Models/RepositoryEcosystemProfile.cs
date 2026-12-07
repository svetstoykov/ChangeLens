namespace ChangeLens.Core.Analysis.RepositoryProfile.Models;

/// <summary>
///     Represents the declared facts of one repository ecosystem.
/// </summary>
/// <param name="Name">The human-readable ecosystem name. Cannot be <see langword="null" />.</param>
/// <param name="Runtimes">The declared runtime or language versions. Cannot be <see langword="null" />.</param>
/// <param name="ManifestPaths">The manifest paths read for this ecosystem. Cannot be <see langword="null" />.</param>
/// <param name="Frameworks">The declared application or UI frameworks. Cannot be <see langword="null" />.</param>
/// <param name="TestFrameworks">The declared or built-in test frameworks. Cannot be <see langword="null" />.</param>
/// <param name="NotablePackages">The notable declared package references. Cannot be <see langword="null" />.</param>
public sealed record RepositoryEcosystemProfile(
    string Name,
    IReadOnlyList<string> Runtimes,
    IReadOnlyList<string> ManifestPaths,
    IReadOnlyList<string> Frameworks,
    IReadOnlyList<string> TestFrameworks,
    IReadOnlyList<string> NotablePackages);
