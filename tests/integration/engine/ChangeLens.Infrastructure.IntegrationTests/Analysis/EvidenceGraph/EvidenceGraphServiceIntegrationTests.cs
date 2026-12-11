using System.Security.Cryptography;
using System.Text;
using ChangeLens.Core.Analysis.ChangeAnatomy.Models;
using ChangeLens.Core.Analysis.EvidenceGraph.Helpers;
using ChangeLens.Core.Analysis.EvidenceGraph.Models;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.EvidenceGraph.Support;
using ChangeLens.Infrastructure.IntegrationTests.Git.Support;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots.Support;
using Xunit;
using EvidenceGraphModel = ChangeLens.Core.Analysis.EvidenceGraph.Models.EvidenceGraph;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.EvidenceGraph;

/// <summary>
///     Verifies evidence graph construction against real frozen Git fixtures.
/// </summary>
public sealed class EvidenceGraphServiceIntegrationTests
{
    /// <summary>
    ///     Asynchronously grows a hunk window to the blank lines around it, so a changed import block is quoted whole.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_HunkWindowGrowsToTheSurroundingBlankLinesWithinTheConfiguredLimit()
    {
        using var repository = new TemporaryGitRepository();
        var beforeLines = new List<string> { "// header", "", "import (" };
        beforeLines.AddRange(Enumerable.Range(1, 10).Select(index => $"    \"package{index}\""));
        beforeLines.AddRange([")", "", "func body() {", "}"]);
        repository.CommitFile("imports.go", string.Join('\n', beforeLines) + "\n", "seed imports");
        var mergeBase = repository.Revision;

        var afterLines = beforeLines.ToList();
        afterLines.Insert(7, "    \"added\"");
        var head = EvidenceGraphHarness.CommitFiles(repository, "add import", [("imports.go", string.Join('\n', afterLines) + "\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "imports.go", "imports.go", SnapshotChangeCategory.Modified);

        var whole = await EvidenceGraphHarness.BuildAsync(
            repository, mergeBase, head, [entry], new EvidenceGraphOptions { MaximumWholeChangedFileLines = 0 });
        var limited = await EvidenceGraphHarness.BuildAsync(
            repository, mergeBase, head, [entry], new EvidenceGraphOptions { MaximumWholeChangedFileLines = 0, MaximumBlockExtensionLines = 1 });

        var block = Assert.Single(whole.Data!.Nodes, node => node.Side == ChangeAnatomySide.After && !node.IsManifestFact);
        Assert.Equal((3, 15), (block.StartLine, block.EndLine));
        Assert.StartsWith("import (", block.QuotedText, StringComparison.Ordinal);
        Assert.EndsWith(")", block.QuotedText, StringComparison.Ordinal);
        var clipped = Assert.Single(limited.Data!.Nodes, node => node.Side == ChangeAnatomySide.After && !node.IsManifestFact);
        Assert.Equal((4, 12), (clipped.StartLine, clipped.EndLine));
    }

    /// <summary>
    ///     Asynchronously quotes a modified file with clamped context on both sides and an exact content hash.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_ModifiedFileYieldsClampedHunkWindowsAndContentHash()
    {
        using var repository = new TemporaryGitRepository();
        var beforeLines = new[]
        {
            "alpha one", "alpha two", "alpha three", "alpha four",
            "alpha five", "alpha six", "alpha seven", "alpha eight",
        };
        repository.CommitFile("alpha.txt", string.Join('\n', beforeLines) + "\n", "seed alpha");
        var mergeBase = repository.Revision;

        var afterLines = beforeLines.ToArray();
        afterLines[1] = "alpha two changed";
        var head = EvidenceGraphHarness.CommitFiles(repository, "modify alpha", [("alpha.txt", string.Join('\n', afterLines) + "\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "alpha.txt", "alpha.txt", SnapshotChangeCategory.Modified);

        var options = new EvidenceGraphOptions { MaximumWholeChangedFileLines = 0, MaximumBlockExtensionLines = 0 };

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry], options);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        var afterNode = Assert.Single(
            graph.Nodes, node => node.Path == "alpha.txt" && node.Side == ChangeAnatomySide.After && !node.IsManifestFact);
        Assert.Equal(1, afterNode.StartLine);
        Assert.Equal(5, afterNode.EndLine);
        var expectedAfter = string.Join('\n', afterLines.Take(5));
        Assert.Equal(expectedAfter, afterNode.QuotedText);
        Assert.Equal("sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(expectedAfter))), afterNode.ContentHash);
        var beforeNode = Assert.Single(
            graph.Nodes, node => node.Path == "alpha.txt" && node.Side == ChangeAnatomySide.Before && !node.IsManifestFact);
        Assert.Equal(1, beforeNode.StartLine);
        Assert.Equal(5, beforeNode.EndLine);
        Assert.Equal(string.Join('\n', beforeLines.Take(5)), beforeNode.QuotedText);
    }

    /// <summary>
    ///     Asynchronously marks the added lines of an After quote and the removed lines of a Before quote, so unchanged context
    ///     around a one-line edit is not presented as changed.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_QuotesCarryTheirChangedLineRanges()
    {
        using var repository = new TemporaryGitRepository();
        var beforeLines = Enumerable.Range(1, 12).Select(index => $"beta line {index:00}").ToArray();
        repository.CommitFile("beta.txt", string.Join('\n', beforeLines) + "\n", "seed beta");
        var mergeBase = repository.Revision;

        var afterLines = beforeLines.ToArray();
        afterLines[2] = "beta line 03 changed";
        afterLines[3] = "beta line 04 changed";
        afterLines[6] = "beta line 07 changed";
        var head = EvidenceGraphHarness.CommitFiles(repository, "modify beta", [("beta.txt", string.Join('\n', afterLines) + "\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(repository, mergeBase, head, "beta.txt", "beta.txt", SnapshotChangeCategory.Modified);

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry]);

        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        var expected = new[] { new EvidenceLineRange(3, 4), new EvidenceLineRange(7, 7) };
        foreach (var side in new[] { ChangeAnatomySide.Before, ChangeAnatomySide.After })
        {
            var node = Assert.Single(graph.Nodes, candidate => candidate.Path == "beta.txt" && candidate.Side == side && !candidate.IsManifestFact);
            Assert.Equal(expected, node.ChangedLines);
        }

        Assert.All(graph.Nodes.Where(node => node.IsManifestFact), node => Assert.Empty(node.ChangedLines));
    }

    /// <summary>
    ///     Asynchronously quotes both sides of a changed file whole when they fit the whole-file limit.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_SmallChangedFileIsQuotedWhole()
    {
        using var repository = new TemporaryGitRepository();
        var beforeLines = Enumerable.Range(1, 12).Select(index => $"small line {index:00}").ToArray();
        repository.CommitFile("small.txt", string.Join('\n', beforeLines) + "\n", "seed small");
        var mergeBase = repository.Revision;

        var afterLines = beforeLines.ToArray();
        afterLines[1] = "small line 02 changed";
        var head = EvidenceGraphHarness.CommitFiles(repository, "modify small", [("small.txt", string.Join('\n', afterLines) + "\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "small.txt", "small.txt", SnapshotChangeCategory.Modified);

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry]);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        foreach (var side in new[] { ChangeAnatomySide.Before, ChangeAnatomySide.After })
        {
            var node = Assert.Single(graph.Nodes, candidate => candidate.Path == "small.txt" && candidate.Side == side && !candidate.IsManifestFact);
            Assert.Equal(1, node.StartLine);
            Assert.Equal(12, node.EndLine);
        }
    }

    /// <summary>
    ///     Asynchronously spends changed budget left after the per-file round on the file's remaining hunk windows.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_LeftoverChangedBudgetQuotesRemainingHunksBeyondThePerFileRound()
    {
        using var repository = new TemporaryGitRepository();
        var lines = Enumerable.Range(1, 40).Select(index => $"hunk line {index:00}").ToArray();
        repository.CommitFile("hunks.txt", string.Join('\n', lines) + "\n", "seed hunks");
        var mergeBase = repository.Revision;

        foreach (var index in new[] { 0, 10, 20, 30 })
        {
            lines[index] += " changed";
        }

        var head = EvidenceGraphHarness.CommitFiles(repository, "modify hunks", [("hunks.txt", string.Join('\n', lines) + "\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "hunks.txt", "hunks.txt", SnapshotChangeCategory.Modified);
        var options = new EvidenceGraphOptions
        {
            MaximumQuoteWindowNodes = 20, ChangedNodeShare = 1.0, MaximumNodesPerChangedFile = 1, MaximumWholeChangedFileLines = 0,
            MaximumBlockExtensionLines = 0,
        };

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry], options);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        Assert.Equal(4, graph.Nodes.Count(node => node.Side == ChangeAnatomySide.After && !node.IsManifestFact));
        Assert.Equal(4, graph.Nodes.Count(node => node.Side == ChangeAnatomySide.Before && !node.IsManifestFact));
    }

    /// <summary>
    ///     Asynchronously states a pure rename as a manifest fact that takes no quote-window slot.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_PureRenameYieldsManifestFactWithoutConsumingWindowBudget()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("old.txt", "renamed payload\n", "seed old");
        repository.CommitFile("other.txt", "other payload\n", "seed other");
        var mergeBase = repository.Revision;

        repository.Move("old.txt", "new.txt");
        repository.WriteFile("other.txt", "other payload\nplus a new line\n");
        repository.Stage("other.txt");
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "rename and modify"]);
        var head = repository.Revision;
        var rename = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "old.txt", "new.txt", SnapshotChangeCategory.Renamed);
        var modified = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "other.txt", "other.txt", SnapshotChangeCategory.Modified);
        var options = new EvidenceGraphOptions { MaximumQuoteWindowNodes = 1, ChangedNodeShare = 1.0 };

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [rename, modified], options);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        var fact = Assert.Single(graph.Nodes, node => node.NodeId == "m001");
        Assert.Equal("manifest fact (Renamed) — path: old.txt → new.txt", fact.QuotedText);
        Assert.Equal(0, fact.StartLine);
        Assert.Equal(0, fact.EndLine);
        Assert.Equal(1, graph.Nodes.Count(node => !node.IsManifestFact));
        Assert.Equal(0, graph.Diagnostics.DroppedWindowCount);
    }

    /// <summary>
    ///     Asynchronously drops windows beyond the budget while keeping the selected count at the budget.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_DropsWindowsBeyondTheBudget()
    {
        using var repository = new TemporaryGitRepository();
        var lines = Enumerable.Range(1, 30).Select(index => $"budget line {index:00}").ToArray();
        repository.CommitFile("budget.txt", string.Join('\n', lines) + "\n", "seed budget");
        var mergeBase = repository.Revision;

        lines[0] = "budget line 01 changed";
        lines[14] = "budget line 15 changed";
        lines[29] = "budget line 30 changed";
        var head = EvidenceGraphHarness.CommitFiles(repository, "modify budget", [("budget.txt", string.Join('\n', lines) + "\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "budget.txt", "budget.txt", SnapshotChangeCategory.Modified);
        var options = new EvidenceGraphOptions
        {
            MaximumQuoteWindowNodes = 2, ChangedNodeShare = 1.0, MaximumWholeChangedFileLines = 0, MaximumBlockExtensionLines = 0,
        };

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry], options);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        Assert.Equal(2, graph.Nodes.Count(node => !node.IsManifestFact));
        Assert.True(graph.Diagnostics.DroppedWindowCount > 0);
    }

    /// <summary>
    ///     Asynchronously anchors a shared-identifier edge on the quote windows of both endpoints.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_SharedIdentifierProducesQuotedMatchEdge()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("consumer.txt", "zorblaxwidget\n", "seed consumer");
        repository.CommitFile("provider.txt", "initialword\n", "seed provider");
        var mergeBase = repository.Revision;

        var head = EvidenceGraphHarness.CommitFiles(repository, "use shared key", [("provider.txt", "initialword\nzorblaxwidget\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "provider.txt", "provider.txt", SnapshotChangeCategory.Modified);

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry]);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        var matchNode = Assert.Single(
            graph.Nodes, node => node.Path == "consumer.txt" && node.Origins.Contains(EvidenceNodeOrigin.MatchWindow));
        var edge = Assert.Single(graph.Edges, candidate => candidate.MatchedValue == "zorblaxwidget");
        Assert.Equal(MatchEdgeKind.SharedIdentifier, edge.Kind);
        Assert.Equal(MatchEdgeAnchor.Quoted, edge.FromAnchor);
        Assert.Equal(MatchEdgeAnchor.Quoted, edge.ToAnchor);
        Assert.Equal(matchNode.NodeId, edge.ToNodeId);
    }

    /// <summary>
    ///     Asynchronously counts a binary changed file as skipped content without failing the build.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_BinaryChangedFileIsCountedAndDoesNotFail()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("payload.bin", "text before\n", "seed binary");
        var mergeBase = repository.Revision;

        repository.WriteFile("payload.bin", "text before\n\u0000binary after\n");
        repository.Stage("payload.bin");
        TemporaryGitRepository.RunGit(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", "make binary"]);
        var head = repository.Revision;
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "payload.bin", "payload.bin", SnapshotChangeCategory.Modified);

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry]);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        Assert.True(graph.Diagnostics.SkipReasons.TryGetValue("binary content", out var count));
        Assert.True(count >= 1);
    }

    /// <summary>
    ///     Asynchronously counts a changed file over the configured blob bound as skipped content without failing the build.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_OversizedChangedFileIsCountedAndDoesNotFail()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("payload.txt", "short\n", "seed payload");
        var mergeBase = repository.Revision;

        repository.CommitFile("payload.txt", new string('x', 256) + "\n", "grow payload");
        var head = repository.Revision;
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "payload.txt", "payload.txt", SnapshotChangeCategory.Modified);

        var result = await EvidenceGraphHarness.BuildAsync(
            repository, mergeBase, head, [entry], readerOptions: new FrozenGitTreeReaderOptions { MaximumBlobBytes = 64 });

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        Assert.True(graph.Diagnostics.SkipReasons.TryGetValue("Skipped because the file exceeds the analysis size limit", out var count));
        Assert.True(count >= 1);
    }

    /// <summary>
    ///     Asynchronously anchors a shared-identifier edge on the quoted identifier line even when a same-named
    ///     path stem appears more frequently in the changed file's anatomy keys.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_SharedIdentifierAnchorsQuotedWhenPathStemHasMoreOccurrences()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("consumer.cs", "var value = zorblaxtoken;\n", "seed consumer");
        repository.CommitFile("zorblaxtoken.cs", "var initial = 1;\n", "seed provider");
        var mergeBase = repository.Revision;

        var head = EvidenceGraphHarness.CommitFiles(
            repository,
            "use identifier matching file stem",
            [("zorblaxtoken.cs", "var initial = 1;\nvar zorblaxtoken = 2;\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "zorblaxtoken.cs", "zorblaxtoken.cs", SnapshotChangeCategory.Modified);

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry]);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        var edge = Assert.Single(graph.Edges, candidate => candidate.MatchedValue == "zorblaxtoken");
        Assert.Equal(MatchEdgeKind.SharedIdentifier, edge.Kind);
        Assert.Equal(MatchEdgeAnchor.Quoted, edge.FromAnchor);
        Assert.Equal(MatchEdgeAnchor.Quoted, edge.ToAnchor);
    }

    /// <summary>
    ///     Asynchronously skips creating a candidate head window for a zero-byte candidate file.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task BuildAsync_EmptyCandidateFileProducesNoCandidateHeadWindow()
    {
        using var repository = new TemporaryGitRepository();
        repository.CommitFile("zorblaxempty.txt", string.Empty, "seed empty candidate");
        repository.CommitFile("provider.txt", "initial\n", "seed provider");
        var mergeBase = repository.Revision;

        var head = EvidenceGraphHarness.CommitFiles(
            repository,
            "reference empty file stem",
            [("provider.txt", "initial\nzorblaxempty\n")]);
        var entry = SnapshotManifestEntryFixtures.CreateEntry(
            repository, mergeBase, head, "provider.txt", "provider.txt", SnapshotChangeCategory.Modified);

        var result = await EvidenceGraphHarness.BuildAsync(repository, mergeBase, head, [entry]);

        Assert.True(result.IsSuccess);
        var graph = Assert.IsType<EvidenceGraphModel>(result.Data);
        Assert.DoesNotContain(graph.Nodes, node => node.Path == "zorblaxempty.txt");
    }

    /// <summary>
    ///     Rejects non-finite <see cref="EvidenceGraphOptions.ChangedNodeShare" /> values during option validation.
    /// </summary>
    /// <param name="changedNodeShare">The non-finite share value.</param>
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void ValidateOptions_NonFiniteChangedNodeShare_Throws(double changedNodeShare)
    {
        Assert.Throws<InvalidOperationException>(() =>
            EvidenceGraphOptionsValidator.Validate(new EvidenceGraphOptions { ChangedNodeShare = changedNodeShare }));
    }
}
