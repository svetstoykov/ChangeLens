using System.Diagnostics;
using ChangeLens.Core.Analysis.ChangeAnatomy.Helpers;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.RelatedTests.Helpers;
using ChangeLens.Core.Analysis.RepositoryProfile.Helpers;
using ChangeLens.Core.Analysis.RepositoryProfile.Interfaces;
using ChangeLens.Core.Analysis.RepositoryProfile.Models;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Services;

/// <summary>
///     Builds a repository stack profile from the manifests in one frozen snapshot.
/// </summary>
/// <remarks>
///     <para>
///         The Engine registers this service as scoped. It serves one analysis request and does not need to be
///         thread-safe.
///     </para>
///     <para>
///         Every manifest is read through the snapshot-scoped frozen reader. The worktree is never opened, and manifest
///         text is treated as untrusted data.
///     </para>
/// </remarks>
/// <param name="readerFactory">The factory that opens the frozen-tree reader for the snapshot. Cannot be <see langword="null" />.</param>
/// <param name="logger">The logger for profile outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="readerFactory" /> or <paramref name="logger" /> is <see langword="null" />.
/// </exception>
public sealed class RepositoryProfileService(
    IFrozenGitTreeReaderFactory readerFactory,
    ILogger<RepositoryProfileService> logger) : IRepositoryProfileService
{
    private static readonly (string Key, string Name)[] EcosystemOrder =
    [
        ("dotnet", RepositoryProfileConstants.DotnetEcosystemName),
        ("node", RepositoryProfileConstants.NodeEcosystemName),
        ("python", RepositoryProfileConstants.PythonEcosystemName),
        ("go", RepositoryProfileConstants.GoEcosystemName),
        ("rust", RepositoryProfileConstants.RustEcosystemName),
        ("java", RepositoryProfileConstants.JavaEcosystemName),
        (RepositoryProfileConstants.KotlinEcosystemKey, RepositoryProfileConstants.KotlinEcosystemName),
        ("cpp", RepositoryProfileConstants.CppEcosystemName),
        ("php", RepositoryProfileConstants.PhpEcosystemName),
        ("ruby", RepositoryProfileConstants.RubyEcosystemName),
        ("scala", RepositoryProfileConstants.ScalaEcosystemName),
        ("shell", RepositoryProfileConstants.ShellEcosystemName),
        (RepositoryProfileConstants.PowerShellEcosystemKey, RepositoryProfileConstants.PowerShellEcosystemName),
        (RepositoryProfileConstants.DockerEcosystemKey, RepositoryProfileConstants.DockerEcosystemName),
    ];

    private readonly IFrozenGitTreeReaderFactory _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
    private readonly ILogger<RepositoryProfileService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<RepositoryStackProfile>> AnalyzeAsync(
        string canonicalPath,
        SnapshotManifest snapshot,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(canonicalPath);
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var started = Stopwatch.GetTimestamp();
        var readerResult = this._readerFactory.Open(canonicalPath, snapshot, RepositoryProfileConstants.MaximumManifestBytes);
        if (readerResult.IsFailure)
        {
            return Result.ErrorFromResult<RepositoryStackProfile>(readerResult);
        }

        var reader = readerResult.Data!;
        var listingResult = await reader.ListTreeAsync(cancellationToken);
        if (listingResult.IsFailure)
        {
            return Result.ErrorFromResult<RepositoryStackProfile>(listingResult);
        }

        var listing = listingResult.Data!;
        var candidates = new Dictionary<string, List<FrozenGitTreeFile>>(StringComparer.Ordinal);
        var markers = new SortedSet<string>(StringComparer.Ordinal);
        var hasCSharpProject = false;
        var hasFSharpProject = false;
        foreach (var file in listing.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ChangeAnatomyPathRules.ExclusionReason(file.Path) is not null)
            {
                continue;
            }

            if (RepositoryManifestPathRules.IsMarker(file.Path))
            {
                markers.Add(file.Path);
            }

            var ecosystem = RepositoryManifestPathRules.EcosystemFor(file.Path);
            if (ecosystem == "dotnet")
            {
                hasCSharpProject |= file.Path.EndsWith(RepositoryProfileConstants.CSharpProjectExtension, StringComparison.OrdinalIgnoreCase);
                hasFSharpProject |= file.Path.EndsWith(RepositoryProfileConstants.FSharpProjectExtension, StringComparison.OrdinalIgnoreCase);
            }

            if (ecosystem is null || file.SizeInBytes > RepositoryProfileConstants.MaximumManifestBytes)
            {
                continue;
            }

            if (!candidates.TryGetValue(ecosystem, out var files))
            {
                files = [];
                candidates.Add(ecosystem, files);
            }

            files.Add(file);
        }

        var selected = SelectManifests(candidates);
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        var blobsResult = await reader.ReadBlobsAsync(selected, (file, blob) =>
        {
            if (blob.HasText)
            {
                texts[file.Path] = string.Join('\n', blob.Lines);
            }
        }, cancellationToken);
        if (blobsResult.IsFailure)
        {
            return Result.ErrorFromResult<RepositoryStackProfile>(blobsResult);
        }

        var builders = this.BuildFacts(selected, texts, candidates, listing.Files);
        var profiles = new List<RepositoryEcosystemProfile>(builders.Count);
        foreach (var (key, name) in EcosystemOrder)
        {
            if (builders.TryGetValue(key, out var builder))
            {
                var displayName = key == "dotnet" && hasFSharpProject
                    ? (hasCSharpProject ? RepositoryProfileConstants.MixedDotnetEcosystemName : RepositoryProfileConstants.FSharpEcosystemName)
                    : name;
                var profileForEcosystem = key == RepositoryProfileConstants.DockerEcosystemKey
                    ? builder.Build(displayName, RepositoryProfileConstants.MaximumDockerBaseImages)
                    : builder.Build(displayName);
                profiles.Add(profileForEcosystem);
            }
        }

        var manifestCount = profiles.Sum(profile => profile.ManifestPaths.Count);
        var profile = new RepositoryStackProfile(
            profiles, [.. markers], RepositoryProfileStackSummary.Build(profiles), manifestCount);
        var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        this._logger.LogInformation(
            "Repository profile detected {EcosystemCount} ecosystem(s), {ManifestCount} manifest(s), and {MarkerCount} marker(s) " +
            "in {ElapsedMilliseconds:0.000} ms.",
            profile.EcosystemCount, profile.ManifestCount, profile.Markers.Count, elapsed);
        if (listing.WasTruncated)
        {
            this._logger.LogWarning("Repository profile read a truncated tree listing; some manifests were not considered.");
        }

        return profile;
    }

    private static List<FrozenGitTreeFile> SelectManifests(IReadOnlyDictionary<string, List<FrozenGitTreeFile>> candidates)
    {
        var selected = new List<FrozenGitTreeFile>();
        foreach (var (key, _) in EcosystemOrder)
        {
            if (!candidates.TryGetValue(key, out var files))
            {
                continue;
            }

            selected.AddRange(files
                .OrderBy(file => file.Path, StringComparer.Ordinal)
                .Take(RepositoryProfileConstants.MaximumManifestsPerEcosystem));
        }

        return selected;
    }

    private Dictionary<string, EcosystemFactsBuilder> BuildFacts(
        IReadOnlyList<FrozenGitTreeFile> selected,
        IReadOnlyDictionary<string, string> texts,
        IReadOnlyDictionary<string, List<FrozenGitTreeFile>> candidates,
        IReadOnlyList<FrozenGitTreeFile> treeFiles)
    {
        var builders = new Dictionary<string, EcosystemFactsBuilder>(StringComparer.Ordinal);
        var gradleManifests = new List<(string Path, EcosystemFactsBuilder Facts)>();
        var nodeFiles = candidates.GetValueOrDefault("node") ?? [];
        var hasTypeScriptConfig = nodeFiles.Any(file =>
            RepositoryManifestPathRules.FileName(file.Path).Equals(
                RepositoryProfileConstants.NodeTypeScriptConfigFileName, StringComparison.OrdinalIgnoreCase));
        foreach (var file in selected)
        {
            if (!texts.TryGetValue(file.Path, out var text))
            {
                this._logger.LogDebug(
                    "Repository profile skipped unreadable manifest {ManifestPath} with reason {SkipReason}.",
                    file.Path, "content was not returned as text");
                continue;
            }

            var key = RepositoryManifestPathRules.EcosystemFor(file.Path)!;
            var isGradle = key == "java" && !RepositoryManifestPathRules.FileName(file.Path)
                .Equals(RepositoryProfileConstants.JavaMavenManifestFileName, StringComparison.OrdinalIgnoreCase);
            var builder = isGradle ? new EcosystemFactsBuilder() : GetBuilder(builders, key);

            var skipReason = key switch
            {
                "dotnet" => DotnetManifestReader.Read(file.Path, text, builder),
                "node" => NodeManifestReader.Read(file.Path, text, builder, hasTypeScriptConfig),
                "python" => PythonManifestReader.Read(file.Path, text, builder),
                "go" => GoManifestReader.Read(file.Path, text, builder),
                "rust" => RustManifestReader.Read(file.Path, text, builder),
                "java" => JavaManifestReader.Read(file.Path, text, builder),
                "cpp" => CppManifestReader.Read(file.Path, text, builder),
                "php" => PhpManifestReader.Read(file.Path, text, builder),
                "ruby" => RubyManifestReader.Read(file.Path, text, builder),
                RepositoryProfileConstants.PowerShellEcosystemKey => PowerShellManifestReader.Read(file.Path, text, builder),
                RepositoryProfileConstants.DockerEcosystemKey => DockerManifestReader.Read(file.Path, text, builder),
                _ => ScalaManifestReader.Read(file.Path, text, builder),
            };
            if (isGradle)
            {
                gradleManifests.Add((file.Path, builder));
            }

            if (skipReason is not null)
            {
                this._logger.LogDebug(
                    "Repository profile skipped manifest {ManifestPath} with reason {SkipReason}.", file.Path, skipReason);
            }
        }

        MergeGradleFacts(gradleManifests, candidates.GetValueOrDefault("java") ?? [], builders);

        if (builders.TryGetValue("python", out var python)
            && HasPythonTestFiles(treeFiles)
            && !python.HasTestFramework("pytest"))
        {
            python.AddTestFramework("unittest");
        }

        if (builders.TryGetValue("go", out var go) && HasGoTestFiles(treeFiles))
        {
            go.AddTestFramework("testing");
        }

        if (builders.TryGetValue("rust", out var rust) && HasRustTestFiles(treeFiles))
        {
            rust.AddTestFramework("built-in");
        }

        if (HasBatsFiles(treeFiles))
        {
            var shell = new EcosystemFactsBuilder();
            shell.AddTestFramework(RepositoryProfileConstants.BatsFrameworkName);
            builders.Add("shell", shell);
        }

        if (treeFiles.Any(file => RelatedTestPathRules.IsPesterTestFile(file.Path)
            && ChangeAnatomyPathRules.ExclusionReason(file.Path) is null))
        {
            GetBuilder(builders, RepositoryProfileConstants.PowerShellEcosystemKey)
                .AddTestFramework(RepositoryProfileConstants.PesterFrameworkName);
        }

        return builders;
    }

    private static void MergeGradleFacts(
        IReadOnlyList<(string Path, EcosystemFactsBuilder Facts)> manifests,
        IReadOnlyList<FrozenGitTreeFile> javaCandidates,
        Dictionary<string, EcosystemFactsBuilder> builders)
    {
        var projectDirectories = javaCandidates
            .Select(file => RepositoryManifestPathRules.GradleProjectMarkerDirectory(file.Path))
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

        foreach (var project in manifests.GroupBy(manifest =>
            RepositoryManifestPathRules.GradleProjectDirectory(manifest.Path, projectDirectories), StringComparer.Ordinal))
        {
            var key = project.Any(manifest => manifest.Facts.DeclaresKotlin) ? RepositoryProfileConstants.KotlinEcosystemKey : "java";
            var builder = GetBuilder(builders, key);
            foreach (var manifest in project)
            {
                builder.Merge(manifest.Facts);
            }
        }
    }

    private static EcosystemFactsBuilder GetBuilder(Dictionary<string, EcosystemFactsBuilder> builders, string key)
    {
        if (!builders.TryGetValue(key, out var builder))
        {
            builder = new EcosystemFactsBuilder();
            builders.Add(key, builder);
        }

        return builder;
    }

    private static bool HasPythonTestFiles(IReadOnlyList<FrozenGitTreeFile> files) => files.Any(file =>
    {
        if (ChangeAnatomyPathRules.ExclusionReason(file.Path) is not null)
        {
            return false;
        }

        var name = RepositoryManifestPathRules.FileName(file.Path);
        return name.EndsWith(".py", StringComparison.OrdinalIgnoreCase)
            && (name.StartsWith("test_", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith("_test.py", StringComparison.OrdinalIgnoreCase));
    });

    private static bool HasGoTestFiles(IReadOnlyList<FrozenGitTreeFile> files) =>
        files.Any(file => ChangeAnatomyPathRules.ExclusionReason(file.Path) is null
            && file.Path.EndsWith("_test.go", StringComparison.OrdinalIgnoreCase));

    private static bool HasRustTestFiles(IReadOnlyList<FrozenGitTreeFile> files) =>
        files.Any(file => ChangeAnatomyPathRules.ExclusionReason(file.Path) is null
            && file.Path.Split('/').Contains("tests", StringComparer.Ordinal));

    private static bool HasBatsFiles(IReadOnlyList<FrozenGitTreeFile> files) =>
        files.Any(file => ChangeAnatomyPathRules.ExclusionReason(file.Path) is null
            && file.Path.EndsWith(RepositoryProfileConstants.ShellBatsFileExtension, StringComparison.OrdinalIgnoreCase));
}
