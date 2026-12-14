using System.Diagnostics;
using ChangeLens.Core.Analysis.ChangeAnatomy.Helpers;
using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Helpers;
using ChangeLens.Core.Analysis.Manifests.Models;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.RelatedTests.Helpers;
using ChangeLens.Core.Analysis.RepositoryProfile.Helpers;
using ChangeLens.Core.Analysis.RepositoryProfile.Interfaces;
using ChangeLens.Core.Analysis.RepositoryProfile.Models;
using ChangeLens.Core.Analysis.Snapshots.Helpers;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Symbols.Constants;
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
/// <param name="manifestParseTimeout">
///     The time allowed for one structured manifest parse, or <see langword="null" /> for the production bound. Integration
///     tests pass a cold-start-safe budget so parallel test load cannot turn a semantic check into a parse timeout.
/// </param>
/// <exception cref="ArgumentNullException">
///     <paramref name="readerFactory" /> or <paramref name="logger" /> is <see langword="null" />.
/// </exception>
public sealed class RepositoryProfileService(
    IFrozenGitTreeReaderFactory readerFactory,
    ILogger<RepositoryProfileService> logger,
    TimeSpan? manifestParseTimeout = null) : IRepositoryProfileService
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
        .. ManifestEcosystems.Order,
    ];

    private readonly IFrozenGitTreeReaderFactory _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
    private readonly ILogger<RepositoryProfileService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    private readonly TimeSpan _manifestParseTimeout = manifestParseTimeout ?? SymbolLimits.ParseTimeout;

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
        var cloudFormationCandidates = new List<FrozenGitTreeFile>();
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

            if (ManifestPathRules.IsCloudFormationCandidate(file.Path))
            {
                cloudFormationCandidates.Add(file);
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
        var cloudFormation = CloudFormationCandidateSelector.Select(cloudFormationCandidates, snapshot.Entries);
        var cloudFormationPaths = cloudFormation.Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        var builders = new Dictionary<string, EcosystemFactsBuilder>(StringComparer.Ordinal);
        var gradleManifests = new List<(string Path, EcosystemFactsBuilder Facts)>();
        var hasTypeScriptConfig = candidates.GetValueOrDefault("node")?.Any(file => RepositoryManifestPathRules.FileName(file.Path).Equals(
            RepositoryProfileConstants.NodeTypeScriptConfigFileName, StringComparison.OrdinalIgnoreCase)) == true;
        var yarnDirectories = listing.Files
            .Where(file => WorkspaceManifestReader.IsYarnLockFile(RepositoryManifestPathRules.FileName(file.Path)))
            .Select(file => RepositoryManifestPathRules.DirectoryName(file.Path))
            .ToHashSet(StringComparer.Ordinal);
        var cloudFormationCount = 0;
        if (listing.WasTruncated)
        {
            var unlisted = await this.ReadUnlistedCloudFormationAsync(
                reader, snapshot.Entries, cloudFormationCandidates, builders, cancellationToken);
            if (unlisted.IsFailure)
            {
                return Result.ErrorFromResult<RepositoryStackProfile>(unlisted);
            }

            cloudFormationCount = unlisted.Data;
        }

        var allSelected = cloudFormation.Concat(selected.Keys).DistinctBy(file => file.Path, StringComparer.Ordinal).ToArray();
        var blobsResult = await reader.ReadBlobsAsync(allSelected, (file, blob) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = selected.GetValueOrDefault(file);
            var probeCloudFormation = cloudFormationCount < RepositoryProfileConstants.MaximumManifestsPerEcosystem
                && cloudFormationPaths.Contains(file.Path);
            if (key is null && !probeCloudFormation)
            {
                return;
            }

            if (!blob.HasText)
            {
                this.LogSkip(file.Path, FrozenGitBlobSkipDescriptions.Describe(blob.SkipReason));
                return;
            }

            var text = string.Join('\n', blob.Lines);
            var structured = key is ManifestEcosystems.OpenApi or ManifestEcosystems.Compose or ManifestEcosystems.Helm
                or ManifestEcosystems.GitHubActions or ManifestEcosystems.GitLabCi or ManifestEcosystems.AzurePipelines;
            if (structured || probeCloudFormation)
            {
                var parsed = ManifestDocumentParser.Parse(file.Path, text, cancellationToken, this._manifestParseTimeout);
                if (parsed.IsSuccess)
                {
                    if (probeCloudFormation)
                    {
                        cloudFormationCount += ReadCloudFormation(file.Path, parsed.Data!, builders);
                    }

                    if (structured)
                    {
                        var facts = new EcosystemFactsBuilder();
                        var reason = StructuredManifestReader.Read(key!, file.Path, parsed.Data!, facts);
                        if (reason is null)
                        {
                            GetBuilder(builders, key!).Merge(facts);
                        }
                        else
                        {
                            this.LogSkip(file.Path, reason);
                        }
                    }
                }
                else if (structured || key is null)
                {
                    this.LogSkip(file.Path, parsed.Errors[0].Code!);
                }
            }

            if (!structured && key is not null)
            {
                var hasYarnLock = yarnDirectories.Contains(RepositoryManifestPathRules.DirectoryName(file.Path));
                this.ReadExistingManifest(file.Path, text, key, hasTypeScriptConfig, hasYarnLock, builders, gradleManifests);
            }
        }, cancellationToken);
        if (blobsResult.IsFailure)
        {
            return Result.ErrorFromResult<RepositoryStackProfile>(blobsResult);
        }

        MergeGradleFacts(gradleManifests, candidates.GetValueOrDefault("java") ?? [], builders);
        AddTreeFacts(builders, listing.Files);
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

    private static Dictionary<FrozenGitTreeFile, string> SelectManifests(IReadOnlyDictionary<string, List<FrozenGitTreeFile>> candidates)
    {
        var selected = new Dictionary<FrozenGitTreeFile, string>();
        foreach (var (key, _) in EcosystemOrder)
        {
            if (key == ManifestEcosystems.Make && candidates.ContainsKey("cpp"))
            {
                continue;
            }

            var files = candidates.GetValueOrDefault(key) ?? [];
            if (key == "cpp" && files.Count > 0)
            {
                files = [.. files, .. candidates.GetValueOrDefault(ManifestEcosystems.Make) ?? []];
            }

            foreach (var file in files.OrderBy(file => file.Path, StringComparer.Ordinal)
                .Take(RepositoryProfileConstants.MaximumManifestsPerEcosystem))
            {
                selected.Add(file, key);
            }
        }

        return selected;
    }

    private async Task<Result<int>> ReadUnlistedCloudFormationAsync(
        IFrozenGitTreeReader reader, IReadOnlyList<SnapshotManifestEntry> entries, IReadOnlyList<FrozenGitTreeFile> listedFiles,
        Dictionary<string, EcosystemFactsBuilder> builders, CancellationToken cancellationToken)
    {
        var listedPaths = listedFiles.Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        var count = 0;
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (count >= RepositoryProfileConstants.MaximumManifestsPerEcosystem)
            {
                break;
            }

            if (!CloudFormationCandidateSelector.IsUnlistedCandidate(entry, listedPaths))
            {
                continue;
            }

            var blobResult = await reader.ReadBlobAsync(entry.HeadObjectId, cancellationToken);
            if (blobResult.IsFailure)
            {
                return Result.ErrorFromResult<int>(blobResult);
            }

            var blob = blobResult.Data!;
            if (!blob.HasText)
            {
                this.LogSkip(entry.Path, FrozenGitBlobSkipDescriptions.Describe(blob.SkipReason));
                continue;
            }

            var parsed = ManifestDocumentParser.Parse(
                entry.Path, string.Join('\n', blob.Lines), cancellationToken, this._manifestParseTimeout);
            if (parsed.IsSuccess)
            {
                count += ReadCloudFormation(entry.Path, parsed.Data!, builders);
            }
            else
            {
                this.LogSkip(entry.Path, parsed.Errors[0].Code!);
            }
        }

        return count;
    }

    private void ReadExistingManifest(
        string path, string text, string key, bool hasTypeScriptConfig, bool hasYarnLock,
        Dictionary<string, EcosystemFactsBuilder> builders, List<(string Path, EcosystemFactsBuilder Facts)> gradleManifests)
    {
        var fileName = RepositoryManifestPathRules.FileName(path);
        var isGradle = key == "java" && !fileName.Equals(RepositoryProfileConstants.JavaMavenManifestFileName, StringComparison.OrdinalIgnoreCase);
        var workspaceFile = key == "node" && WorkspaceManifestReader.IsNodeWorkspaceManifest(fileName);
        var workspaceTool = workspaceFile || key == ManifestEcosystems.Bazel;
        var builder = isGradle || workspaceTool ? new EcosystemFactsBuilder() : GetBuilder(builders, key);
        var skipReason = key switch
        {
            "dotnet" => DotnetManifestReader.Read(path, text, builder),
            "node" when workspaceFile => WorkspaceManifestReader.Read(path, text, builder),
            "node" => ReadNode(path, text, builder, hasTypeScriptConfig, hasYarnLock),
            "python" => PythonManifestReader.Read(path, text, builder),
            "go" => GoManifestReader.Read(path, text, builder),
            "rust" => RustManifestReader.Read(path, text, builder),
            "java" => JavaManifestReader.Read(path, text, builder),
            "cpp" => CppManifestReader.Read(path, text, builder),
            "php" => PhpManifestReader.Read(path, text, builder),
            "ruby" => RubyManifestReader.Read(path, text, builder),
            RepositoryProfileConstants.PowerShellEcosystemKey => PowerShellManifestReader.Read(path, text, builder),
            RepositoryProfileConstants.DockerEcosystemKey => DockerManifestReader.Read(path, text, builder),
            ManifestEcosystems.Bazel => WorkspaceManifestReader.Read(path, text, builder),
            ManifestEcosystems.Make or ManifestEcosystems.Just => RecordPresence(path, builder),
            _ => ScalaManifestReader.Read(path, text, builder),
        };
        if (isGradle)
        {
            gradleManifests.Add((path, builder));
        }
        else if (workspaceTool && skipReason is null)
        {
            GetBuilder(builders, key).Merge(builder);
        }

        if (skipReason is not null)
        {
            this.LogSkip(path, skipReason);
        }
    }

    private void LogSkip(string path, string reason) =>
        this._logger.LogDebug("Repository profile skipped manifest {ManifestPath} with reason {SkipReason}.", path, reason);

    private static int ReadCloudFormation(string path, ManifestNode root, Dictionary<string, EcosystemFactsBuilder> builders)
    {
        if (!ManifestStructureRules.IsCloudFormation(root))
        {
            return 0;
        }

        StructuredManifestReader.Read(ManifestEcosystems.CloudFormation, path, root, GetBuilder(builders, ManifestEcosystems.CloudFormation));
        return 1;
    }

    private static string? ReadNode(string path, string text, EcosystemFactsBuilder facts, bool hasTypeScriptConfig, bool hasYarnLock)
    {
        var reason = NodeManifestReader.Read(path, text, facts, hasTypeScriptConfig);
        return reason is null && RepositoryManifestPathRules.FileName(path)
            .Equals(RepositoryProfileConstants.NodePackageFileName, StringComparison.OrdinalIgnoreCase)
            ? WorkspaceManifestReader.Read(path, text, facts, hasYarnLock)
            : reason;
    }

    private static string? RecordPresence(string path, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        return null;
    }

    private static void AddTreeFacts(Dictionary<string, EcosystemFactsBuilder> builders, IReadOnlyList<FrozenGitTreeFile> treeFiles)
    {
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
