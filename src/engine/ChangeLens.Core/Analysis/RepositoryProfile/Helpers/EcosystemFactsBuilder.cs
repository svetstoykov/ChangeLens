using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.RepositoryProfile.Models;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Accumulates declared facts for one ecosystem and builds the capped immutable profile.
/// </summary>
internal sealed class EcosystemFactsBuilder
{
    private readonly List<string> _manifestPaths = [];
    private readonly SortedSet<string> _runtimes = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _frameworks = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _testFrameworks = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _notablePackages = new(StringComparer.Ordinal);

    /// <summary>Gets whether the JVM manifest declares Kotlin.</summary>
    internal bool DeclaresKotlin { get; set; }

    /// <summary>Combines the declared facts of another manifest with this ecosystem.</summary>
    /// <param name="manifest">The facts read from the manifest.</param>
    internal void Merge(EcosystemFactsBuilder manifest)
    {
        foreach (var path in manifest._manifestPaths)
        {
            this.AddManifest(path);
        }

        this._runtimes.UnionWith(manifest._runtimes);
        this._frameworks.UnionWith(manifest._frameworks);
        this._testFrameworks.UnionWith(manifest._testFrameworks);
        this._notablePackages.UnionWith(manifest._notablePackages);
    }

    /// <summary>
    ///     Records a manifest path read for this ecosystem.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    internal void AddManifest(string path)
    {
        if (!this._manifestPaths.Contains(path, StringComparer.Ordinal))
        {
            this._manifestPaths.Add(path);
        }
    }

    /// <summary>
    ///     Records a declared runtime or language version.
    /// </summary>
    /// <param name="runtime">The runtime value. Cannot be <see langword="null" /> or empty.</param>
    internal void AddRuntime(string runtime)
    {
        if (IsPublishable(runtime))
        {
            this._runtimes.Add(runtime.Trim());
        }
    }

    /// <summary>
    ///     Records a declared framework display name.
    /// </summary>
    /// <param name="framework">The framework display name. Cannot be <see langword="null" /> or empty.</param>
    internal void AddFramework(string framework)
    {
        if (IsPublishable(framework))
        {
            this._frameworks.Add(framework.Trim());
        }
    }

    /// <summary>
    ///     Records a declared or built-in test framework display name.
    /// </summary>
    /// <param name="testFramework">The test framework display name. Cannot be <see langword="null" /> or empty.</param>
    internal void AddTestFramework(string testFramework)
    {
        if (IsPublishable(testFramework))
        {
            this._testFrameworks.Add(testFramework.Trim());
        }
    }

    /// <summary>
    ///     Records a declared package reference.
    /// </summary>
    /// <param name="package">The package name. Cannot be <see langword="null" /> or empty.</param>
    internal void AddPackage(string package)
    {
        if (IsPublishable(package))
        {
            this._notablePackages.Add(package.Trim());
        }
    }

    private static bool IsPublishable(string value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Trim().Length <= RepositoryProfileConstants.MaximumFactValueLength;

    /// <summary>
    ///     Returns whether a test framework was already recorded.
    /// </summary>
    /// <param name="testFramework">The test framework display name. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the framework is already recorded.</returns>
    internal bool HasTestFramework(string testFramework) => this._testFrameworks.Contains(testFramework);

    /// <summary>
    ///     Builds the capped immutable ecosystem profile.
    /// </summary>
    /// <param name="name">The ecosystem display name. Cannot be <see langword="null" />.</param>
    /// <param name="maximumRuntimes">The number of runtime entries to publish.</param>
    /// <returns>The ecosystem profile with deterministic ordering and package cap.</returns>
    internal RepositoryEcosystemProfile Build(string name, int maximumRuntimes = int.MaxValue) => new(
        name,
        this._runtimes.Take(maximumRuntimes).ToArray(),
        this._manifestPaths.OrderBy(path => path, StringComparer.Ordinal).ToArray(),
        [.. this._frameworks],
        [.. this._testFrameworks],
        this._notablePackages.Take(RepositoryProfileConstants.MaximumNotablePackagesPerEcosystem).ToArray());
}
