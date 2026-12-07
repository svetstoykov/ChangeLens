namespace ChangeLens.Core.Analysis.RepositoryProfile.Models;

/// <summary>
///     Represents the declared stack of one frozen repository snapshot.
/// </summary>
/// <param name="Ecosystems">The detected ecosystems in stable order. Cannot be <see langword="null" />.</param>
/// <param name="Markers">The detected container and CI marker paths in stable order. Cannot be <see langword="null" />.</param>
/// <param name="StackSummary">A concise progress summary of the detected stack. Cannot be <see langword="null" />.</param>
/// <param name="ManifestCount">The number of manifest paths read across every ecosystem.</param>
public sealed record RepositoryStackProfile(
    IReadOnlyList<RepositoryEcosystemProfile> Ecosystems,
    IReadOnlyList<string> Markers,
    string StackSummary,
    int ManifestCount)
{
    /// <summary>
    ///     Gets the number of detected ecosystems.
    /// </summary>
    public int EcosystemCount => this.Ecosystems.Count;
}
