using System.Diagnostics;
using ChangeLens.Core.Analysis.ChangeAnatomy.Helpers;
using ChangeLens.Core.Analysis.RelatedTests.Constants;
using ChangeLens.Core.Analysis.RelatedTests.Helpers;
using ChangeLens.Core.Analysis.RelatedTests.Interfaces;
using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.Snapshots.Helpers;
using ChangeLens.Core.Analysis.Snapshots.Interfaces;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Git.Constants;
using ChangeLens.Core.Git.Helpers;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Analysis.RelatedTests.Services;

/// <summary>
///     Discovers, confirms, links, and ranks test files that are statically related to a frozen change.
/// </summary>
/// <remarks>
///     <para>
///         The Engine registers this service as scoped. It serves one analysis request and does not need to be
///         thread-safe.
///     </para>
///     <para>
///         Every source and test file is read through the snapshot-scoped frozen reader. A static link is evidence of a
///         reference or name relationship; it never claims that a test covers or passes for the change.
///     </para>
/// </remarks>
/// <param name="readerFactory">The factory that opens the frozen-tree reader for the snapshot. Cannot be <see langword="null" />.</param>
/// <param name="extractor">The language-aware symbol extractor. Cannot be <see langword="null" />.</param>
/// <param name="logger">The logger for discovery flow and outcomes. Cannot be <see langword="null" />.</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="readerFactory" />, <paramref name="extractor" />, or <paramref name="logger" /> is
///     <see langword="null" />.
/// </exception>
public sealed class RelatedTestDiscoveryService(
    IFrozenGitTreeReaderFactory readerFactory,
    ISymbolExtractor extractor,
    ILogger<RelatedTestDiscoveryService> logger) : IRelatedTestDiscoveryService
{
    private readonly IFrozenGitTreeReaderFactory _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
    private readonly ISymbolExtractor _extractor = extractor ?? throw new ArgumentNullException(nameof(extractor));
    private readonly ILogger<RelatedTestDiscoveryService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task<Result<RelatedTestDiscovery>> DiscoverAsync(
        string canonicalPath,
        SnapshotManifest snapshot,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(canonicalPath);
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        var started = Stopwatch.GetTimestamp();
        var readerResult = this._readerFactory.Open(canonicalPath, snapshot);
        if (readerResult.IsFailure)
        {
            return Result.ErrorFromResult<RelatedTestDiscovery>(readerResult);
        }

        var reader = readerResult.Data!;
        var listingResult = await reader.ListTreeAsync(cancellationToken);
        if (listingResult.IsFailure)
        {
            return Result.ErrorFromResult<RelatedTestDiscovery>(listingResult);
        }

        var listing = listingResult.Data!;
        var treeFiles = listing.Files
            .Where(file => ChangeAnatomyPathRules.ExclusionReason(file.Path) is null)
            .ToArray();
        var treeByPath = treeFiles.ToDictionary(file => file.Path, StringComparer.Ordinal);
        var changedPaths = snapshot.Entries.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);
        var changedSupported = snapshot.Entries
            .Where(entry => SymbolLanguageRules.IsSupported(entry.Path)
                && ChangeAnatomyPathRules.ExclusionReason(entry.Path) is null
                && entry.MergeBaseEntryMode != GitEntryModeConstants.Gitlink
                && entry.HeadEntryMode != GitEntryModeConstants.Gitlink)
            .ToArray();
        var skipReasons = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var afterExtractions = new Dictionary<string, SymbolExtractionResult>(StringComparer.Ordinal);
        var beforeExtractions = new Dictionary<string, SymbolExtractionResult>(StringComparer.Ordinal);
        var afterFiles = changedSupported
            .Where(entry => !IsAbsent(entry.HeadObjectId) && treeByPath.ContainsKey(entry.Path))
            .Select(entry => treeByPath[entry.Path])
            .ToArray();
        var afterTextsResult = await ReadTextsAsync(reader, afterFiles, cancellationToken);
        if (afterTextsResult.IsFailure)
        {
            return Result.ErrorFromResult<RelatedTestDiscovery>(afterTextsResult);
        }

        var afterTexts = afterTextsResult.Data!;
        foreach (var entry in changedSupported)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var language = SymbolLanguageRules.LanguageForPath(entry.Path)!;
            if (!IsAbsent(entry.HeadObjectId))
            {
                if (!afterTexts.TryGetValue(entry.Path, out var text))
                {
                    Count(skipReasons, "changed blob not readable");
                    continue;
                }

                var extractionResult = await this._extractor.ExtractAsync(language, entry.Path, text, cancellationToken);
                if (extractionResult.IsSuccess)
                {
                    afterExtractions[entry.Path] = extractionResult.Data!;
                }
                else
                {
                    Count(skipReasons, extractionResult.Errors[0].Code ?? "changed file parse failed");
                }

                continue;
            }

            if (IsAbsent(entry.MergeBaseObjectId))
            {
                Count(skipReasons, "deleted blob absent");
                continue;
            }

            var beforeBlobResult = await reader.ReadBlobAsync(entry.MergeBaseObjectId, cancellationToken);
            if (beforeBlobResult.IsFailure)
            {
                return Result.ErrorFromResult<RelatedTestDiscovery>(beforeBlobResult);
            }

            var beforeBlob = beforeBlobResult.Data!;
            if (!beforeBlob.HasText)
            {
                Count(skipReasons, FrozenGitBlobSkipDescriptions.Describe(beforeBlob.SkipReason));
                continue;
            }

            var beforeExtraction = await this._extractor.ExtractAsync(
                language, entry.Path, string.Join('\n', beforeBlob.Lines), cancellationToken);
            if (beforeExtraction.IsSuccess)
            {
                beforeExtractions[entry.Path] = beforeExtraction.Data!;
            }
            else
            {
                Count(skipReasons, beforeExtraction.Errors[0].Code ?? "deleted file parse failed");
            }
        }

        var targets = BuildTargets(changedSupported, afterExtractions, beforeExtractions);
        var targetsByName = targets
            .GroupBy(target => ReferenceKey(target.Name, SymbolLanguageRules.LanguageForPath(target.Path)), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);
        var changedStems = BuildChangedStems(changedSupported);
        var candidatePaths = SelectCandidatePaths(
            changedSupported, treeFiles, treeByPath.Keys.ToHashSet(StringComparer.Ordinal), changedPaths);
        var candidateCapExceeded = candidatePaths.Length > RelatedTestConstants.MaximumCandidateFiles;
        var selectedPaths = candidatePaths.Take(RelatedTestConstants.MaximumCandidateFiles).ToArray();
        var candidateFiles = selectedPaths.Select(path => treeByPath[path]).ToArray();
        var candidateTextsResult = await ReadTextsAsync(reader, candidateFiles, cancellationToken);
        if (candidateTextsResult.IsFailure)
        {
            return Result.ErrorFromResult<RelatedTestDiscovery>(candidateTextsResult);
        }

        var candidateTexts = candidateTextsResult.Data!;
        var confirmed = new List<(string Path, SymbolExtractionResult Extraction)>();
        var helperFileCount = 0;
        foreach (var path in selectedPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!afterExtractions.TryGetValue(path, out var extraction))
            {
                if (!candidateTexts.TryGetValue(path, out var text))
                {
                    Count(skipReasons, "candidate blob not readable");
                    continue;
                }

                var language = SymbolLanguageRules.LanguageForPath(path)!;
                var extractionResult = await this._extractor.ExtractAsync(language, path, text, cancellationToken);
                if (extractionResult.IsFailure)
                {
                    Count(skipReasons, extractionResult.Errors[0].Code ?? "candidate parse failed");
                    continue;
                }

                extraction = extractionResult.Data!;
            }

            if (extraction.TestDeclarations.Count == 0)
            {
                helperFileCount++;
                continue;
            }

            confirmed.Add((path, extraction));
        }

        var linkedFiles = new List<RelatedTestFile>(confirmed.Count);
        var caseTotals = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (path, extraction) in confirmed)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var related = Link(path, extraction, changedPaths, targetsByName, changedStems, treeByPath[path].ObjectId);
            if (related is null)
            {
                continue;
            }

            linkedFiles.Add(related);
            caseTotals[path] = extraction.TestDeclarations.Count;
        }

        IReadOnlySet<string> workspaceRoots = new HashSet<string>(StringComparer.Ordinal);
        if (linkedFiles.Count > 0)
        {
            var workspaceRootsResult = await WorkspaceRootResolver.ResolveAsync(
                reader, treeFiles, linkedFiles, cancellationToken,
                (path, reason) => this._logger.LogDebug(
                    "Workspace root resolution skipped {ManifestPath}: {Reason}.", path, reason));
            if (workspaceRootsResult.IsFailure)
            {
                return Result.ErrorFromResult<RelatedTestDiscovery>(workspaceRootsResult);
            }

            workspaceRoots = workspaceRootsResult.Data!;
        }

        var ordered = linkedFiles
            .OrderByDescending(file => file.LinkKinds.Contains(RelatedTestLinkKind.Changed))
            .ThenByDescending(file => file.LinkedSymbols.Count)
            .ThenByDescending(file => file.LinkKinds.Contains(RelatedTestLinkKind.FilenameMatch))
            .ThenByDescending(file => SharesWorkspaceWithLinkedSource(file, workspaceRoots))
            .ThenBy(file => file.Path, StringComparer.Ordinal)
            .ToArray();
        var totalLinkedCases = caseTotals.Values.Sum();
        var caseCapExceeded = caseTotals.Values.Any(count => count > RelatedTestConstants.MaximumCasesPerFile);
        var returned = ordered.Take(RelatedTestConstants.MaximumPublishedFiles).ToArray();
        var truncated = ordered.Length > RelatedTestConstants.MaximumPublishedFiles
            || caseCapExceeded
            || candidateCapExceeded
            || listing.WasTruncated;
        var diagnostics = new RelatedTestDiagnostics(
            changedSupported.Length,
            targets.Select(target => (target.Path, target.Name)).Distinct().Count(),
            candidatePaths.Length,
            selectedPaths.Length,
            confirmed.Count,
            helperFileCount,
            ordered.Length,
            candidateCapExceeded,
            skipReasons);
        var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        this._logger.LogInformation(
            "Related-test discovery considered {CandidateFileCount} candidate(s), confirmed {ConfirmedTestFileCount} test file(s), " +
            "linked {LinkedFileCount} file(s) with {LinkedCaseCount} case(s), and returned {ReturnedFileCount} file(s) in " +
            "{ElapsedMilliseconds:0.000} ms.",
            diagnostics.CandidateFileCount, diagnostics.ConfirmedTestFileCount, ordered.Length, totalLinkedCases,
            returned.Length, elapsed);
        if (listing.WasTruncated)
        {
            this._logger.LogWarning("Related-test discovery read a truncated tree listing; some test files were not considered.");
        }

        if (candidateCapExceeded)
        {
            this._logger.LogWarning(
                "Related-test discovery truncated candidate files at the configured {MaximumCandidateFiles}-file cap.",
                RelatedTestConstants.MaximumCandidateFiles);
        }

        if (ordered.Length > RelatedTestConstants.MaximumPublishedFiles)
        {
            this._logger.LogWarning(
                "Related-test discovery truncated published files at the configured {MaximumPublishedFiles}-file cap.",
                RelatedTestConstants.MaximumPublishedFiles);
        }

        if (caseCapExceeded)
        {
            this._logger.LogWarning(
                "Related-test discovery truncated test cases at the configured {MaximumCasesPerFile}-case cap.",
                RelatedTestConstants.MaximumCasesPerFile);
        }

        return new RelatedTestDiscovery(returned, ordered.Length, totalLinkedCases, truncated, diagnostics);
    }

    private static IReadOnlyList<ChangedSymbolTarget> BuildTargets(
        IReadOnlyList<SnapshotManifestEntry> changedSupported,
        IReadOnlyDictionary<string, SymbolExtractionResult> afterExtractions,
        IReadOnlyDictionary<string, SymbolExtractionResult> beforeExtractions)
    {
        var targets = new List<ChangedSymbolTarget>();
        var seen = new HashSet<(string Path, string Name, string? ContainerName, bool IsDeletedOnly)>();
        foreach (var entry in changedSupported)
        {
            var isDeletedOnly = IsAbsent(entry.HeadObjectId);
            var extraction = isDeletedOnly
                ? beforeExtractions.GetValueOrDefault(entry.Path)
                : afterExtractions.GetValueOrDefault(entry.Path);
            if (extraction is null)
            {
                continue;
            }

            foreach (var symbol in extraction.VerifiedSymbols)
            {
                if (symbol.Name.Length < RelatedTestConstants.MinimumSymbolNameLength
                    || !seen.Add((entry.Path, symbol.Name, symbol.ContainerName, isDeletedOnly)))
                {
                    continue;
                }

                targets.Add(new ChangedSymbolTarget(entry.Path, symbol.Name, symbol.ContainerName, isDeletedOnly));
            }
        }

        return targets;
    }

    private static IReadOnlyList<ChangedStem> BuildChangedStems(IReadOnlyList<SnapshotManifestEntry> changedSupported)
    {
        var stems = new List<ChangedStem>(changedSupported.Count);
        foreach (var entry in changedSupported)
        {
            var language = SymbolLanguageRules.LanguageForPath(entry.Path);
            if (language is null)
            {
                continue;
            }

            var stem = RelatedTestPathRules.NormalizedStem(entry.Path, language, RelatedTestPathRules.IsTestPath(entry.Path));
            var originalStem = entry.OriginalPath is null
                ? null
                : RelatedTestPathRules.NormalizedStem(
                    entry.OriginalPath, language, RelatedTestPathRules.IsTestPath(entry.OriginalPath));
            stems.Add(new ChangedStem(entry.Path, language, stem, originalStem));
        }

        return stems;
    }

    private static string[] SelectCandidatePaths(
        IReadOnlyList<SnapshotManifestEntry> changedSupported,
        IReadOnlyList<FrozenGitTreeFile> treeFiles,
        IReadOnlySet<string> treePaths,
        IReadOnlySet<string> changedPaths)
    {
        var changedAfterPaths = changedSupported
            .Where(entry => !IsAbsent(entry.HeadObjectId) && treePaths.Contains(entry.Path))
            .Select(entry => entry.Path)
            .ToArray();
        var changedTestPaths = changedAfterPaths
            .Where(RelatedTestPathRules.IsTestPath)
            .OrderBy(path => path, StringComparer.Ordinal);
        var changedOtherPaths = changedAfterPaths
            .Where(path => !RelatedTestPathRules.IsTestPath(path) && !SymbolLanguageRules.IsManifest(SymbolLanguageRules.LanguageForPath(path)!))
            .OrderBy(path => path, StringComparer.Ordinal);
        var changedDirectories = changedSupported
            .Select(entry => RepositoryRelativePath.Segments(entry.Path))
            .Select(segments => segments.Length <= 1 ? [] : segments[..^1])
            .ToArray();
        var unchangedTestPaths = treeFiles
            .Where(file => !changedPaths.Contains(file.Path) && RelatedTestPathRules.IsTestPath(file.Path))
            .Select(file => file.Path)
            .OrderBy(path => RelatedTestPathRules.DirectoryDistance(path, changedDirectories))
            .ThenBy(path => path, StringComparer.Ordinal);
        return changedTestPaths
            .Concat(changedOtherPaths)
            .Concat(unchangedTestPaths)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static RelatedTestFile? Link(
        string path,
        SymbolExtractionResult extraction,
        IReadOnlySet<string> changedPaths,
        IReadOnlyDictionary<string, ChangedSymbolTarget[]> targetsByName,
        IReadOnlyList<ChangedStem> changedStems,
        string objectId)
    {
        var language = SymbolLanguageRules.LanguageForPath(path)!;
        var linkKinds = new HashSet<RelatedTestLinkKind>();
        var linkedPaths = new SortedSet<string>(StringComparer.Ordinal);
        var linkedSymbols = new SortedSet<string>(StringComparer.Ordinal);
        if (changedPaths.Contains(path))
        {
            linkKinds.Add(RelatedTestLinkKind.Changed);
        }

        foreach (var reference in extraction.References)
        {
            if (reference.Name.Length < RelatedTestConstants.MinimumSymbolNameLength
                || !targetsByName.TryGetValue(ReferenceKey(reference.Name, language), out var matchingTargets))
            {
                continue;
            }

            foreach (var target in matchingTargets)
            {
                if (target.Path.Equals(path, StringComparison.Ordinal))
                {
                    continue;
                }

                if (IsStopName(reference.Name) && !IsQualified(reference, target))
                {
                    continue;
                }

                linkedPaths.Add(target.Path);
                linkedSymbols.Add(target.Name);
                linkKinds.Add(RelatedTestLinkKind.SymbolReference);
            }
        }

        var testStem = RelatedTestPathRules.NormalizedStem(path, language, true);
        foreach (var changedStem in changedStems)
        {
            if (changedStem.Path.Equals(path, StringComparison.Ordinal)
                || !LanguagesMatchForFilename(changedStem.Language, language))
            {
                continue;
            }

            if (!testStem.Equals(changedStem.Stem, StringComparison.Ordinal)
                && (changedStem.OriginalStem is null || !testStem.Equals(changedStem.OriginalStem, StringComparison.Ordinal)))
            {
                continue;
            }

            linkedPaths.Add(changedStem.Path);
            linkKinds.Add(RelatedTestLinkKind.FilenameMatch);
        }

        if (linkKinds.Count == 0)
        {
            return null;
        }

        var cases = extraction.TestDeclarations
            .Take(RelatedTestConstants.MaximumCasesPerFile)
            .Select(declaration => new RelatedTestCase(declaration.Name, declaration.Line))
            .ToArray();
        var framework = extraction.TestDeclarations.Select(declaration => declaration.Framework).FirstOrDefault(value => value.HasValue);
        var orderedKinds = Enum.GetValues<RelatedTestLinkKind>().Where(linkKinds.Contains).ToArray();
        return new RelatedTestFile(
            path, objectId, language, framework, orderedKinds, [.. linkedPaths], [.. linkedSymbols], cases);
    }

    private static string ReferenceKey(string name, string? language) =>
        language == SymbolLanguageIds.PowerShell ? name.ToUpperInvariant() : name;

    private static bool LanguagesMatchForFilename(string sourceLanguage, string testLanguage) =>
        sourceLanguage.Equals(testLanguage, StringComparison.Ordinal)
        || (SymbolLanguageRules.IsComponent(sourceLanguage)
            && testLanguage is SymbolLanguageIds.TypeScript or SymbolLanguageIds.JavaScript);

    private static bool IsQualified(SymbolReference reference, ChangedSymbolTarget target)
    {
        if (reference.Kind == SymbolReferenceKind.Imported)
        {
            return true;
        }

        return reference.ContainerName is not null
            && target.ContainerName is not null
            && reference.ContainerName.Equals(target.ContainerName, StringComparison.Ordinal);
    }

    private static bool IsStopName(string name) => RelatedTestConstants.StopNames.Contains(name);

    private static bool SharesWorkspaceWithLinkedSource(RelatedTestFile file, IReadOnlySet<string> workspaceRoots)
    {
        var testRoot = WorkspaceRootResolver.ClosestRoot(file.Path, workspaceRoots);
        return testRoot is not null && file.LinkedChangedPaths.Any(path =>
            WorkspaceRootResolver.ClosestRoot(path, workspaceRoots) == testRoot);
    }

    private static bool IsAbsent(string objectId) =>
        string.IsNullOrWhiteSpace(objectId) || objectId.All(static character => character == '0');

    private static void Count(IDictionary<string, int> counts, string reason) =>
        counts[reason] = counts.TryGetValue(reason, out var count) ? count + 1 : 1;

    private static async Task<Result<Dictionary<string, string>>> ReadTextsAsync(
        IFrozenGitTreeReader reader,
        IReadOnlyList<FrozenGitTreeFile> files,
        CancellationToken cancellationToken)
    {
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        if (files.Count == 0)
        {
            return Result.Success(texts);
        }

        var result = await reader.ReadBlobsAsync(files, (file, blob) =>
        {
            if (blob.HasText)
            {
                texts[file.Path] = string.Join('\n', blob.Lines);
            }
        }, cancellationToken);
        return result.IsFailure ? Result.ErrorFromResult<Dictionary<string, string>>(result) : Result.Success(texts);
    }
}
