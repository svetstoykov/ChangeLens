using System.Text.Json;
using System.Text;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol;

/// <summary>
///     Verifies measured comparison target pages remain bounded across a high-cardinality repository.
/// </summary>
[Collection(typeof(EngineProcessCollection))]
public sealed class ComparisonCapacityProtocolTests
{
    private const int TargetPageBudgetBytes = 48 * 1024;
    private const long MaximumEngineWorkingSetBytes = 512L * 1024 * 1024;
    private const long MaximumEngineWorkingSetGrowthBytes = 256L * 1024 * 1024;

    /// <summary>
    ///     Asynchronously verifies high-cardinality target paging is complete, ordered, bounded, and change-aware.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task EnginePagesHighCardinalityTargetsWithin48KiBAndRejectsChangedContinuation()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        ProtocolTestEngine? engine = null;
        CancellationTokenSource? workingSetSamplerCancellation = null;
        Task? workingSetSampler = null;
        try
        {
            var repository = Path.Combine(root, "repository");
            ProtocolTestGit.Run(["init", "--initial-branch=main", repository]);
            ProtocolTestGit.Run(["-C", repository, "config", "user.name", "ChangeLens Test"]);
            ProtocolTestGit.Run(["-C", repository, "config", "user.email", "changelens@example.invalid"]);
            await File.WriteAllTextAsync(Path.Combine(repository, "fixture.txt"), "fixture\n", TestContext.Current.CancellationToken);
            ProtocolTestGit.Run(["-C", repository, "add", "--", "fixture.txt"]);
            ProtocolTestGit.Run(["-C", repository, "commit", "--quiet", "--no-gpg-sign", "-m", "fixture"]);
            var revision = ProtocolTestGit.Run(["-C", repository, "rev-parse", "HEAD"]).Trim();
            var expected = CreateRefFixtures(repository, revision);

            engine = ProtocolTestEngine.Start();
            engine.Process.Refresh();
            var baselineWorkingSetBytes = engine.Process.WorkingSet64;
            var workingSetSampleLock = new object();
            var sampledPeakWorkingSetBytes = baselineWorkingSetBytes;
            var runningEngine = engine.Process;
            workingSetSamplerCancellation = new CancellationTokenSource();
            workingSetSampler = SampleWorkingSetAsync(TrySampleEngineWorkingSet, workingSetSamplerCancellation.Token);
            var emitted = new List<string>();
            string? after = null;
            string? token = null;
            var maximumResponseBytes = 0;
            var pageCount = 0;
            var unsupportedTargetCounts = new List<int>();
            var sawEscapedQuote = false;
            while (true)
            {
                object parameters = after is null
                    ? new { path = repository }
                    : new { path = repository, after, targetSetToken = token };
                await engine.StandardInput.WriteLineAsync(
                    Request("capacity", "comparisons.listTargets", parameters));
                var responseLine = await engine.ReadResponseLineAsync(TimeSpan.FromSeconds(35));
                Assert.True(TrySampleEngineWorkingSet(), "The Engine exited while target pages were being sampled.");
                using var response = JsonDocument.Parse(responseLine);
                var responseBytes = Encoding.UTF8.GetByteCount(response.RootElement.GetRawText());
                maximumResponseBytes = Math.Max(maximumResponseBytes, responseBytes);
                pageCount++;
                sawEscapedQuote |= responseLine.Contains("\\\"", StringComparison.Ordinal) ||
                                   responseLine.Contains("\\u0022", StringComparison.Ordinal);
                Assert.True(responseBytes <= TargetPageBudgetBytes, $"Measured {responseBytes} bytes.");
                var result = response.RootElement.GetProperty("result");
                emitted.AddRange(result.GetProperty("targets").EnumerateArray().Select(target => target.GetProperty("fullName").GetString()!));
                unsupportedTargetCounts.Add(result.GetProperty("unsupportedTargetCount").GetInt32());
                after = result.GetProperty("nextCursor").GetString();
                token = result.GetProperty("targetSetToken").GetString();
                if (after is null)
                {
                    break;
                }
            }

            Assert.Equal(expected, emitted);
            Assert.Equal(emitted.Count, emitted.Distinct(StringComparer.Ordinal).Count());
            Assert.DoesNotContain("refs/heads/main", emitted);
            Assert.All(unsupportedTargetCounts, count => Assert.Equal(0, count));
            Assert.True(pageCount > 1);
            Assert.True(maximumResponseBytes > 0);
            Assert.True(sawEscapedQuote);
            File.WriteAllText(Path.Combine(repository, ".git", "refs", "heads", "changed-between-pages"), revision + "\n");
            await engine.StandardInput.WriteLineAsync(Request("changed", "comparisons.listTargets", new { path = repository, after = emitted[0], targetSetToken = token }));
            var changedResponse = await engine.ReadResponseLineAsync(TimeSpan.FromSeconds(35));
            Assert.True(TrySampleEngineWorkingSet(), "The Engine exited while the changed-target response was being sampled.");
            using var changed = JsonDocument.Parse(changedResponse);
            Assert.Equal("comparison.targetsChanged", changed.RootElement.GetProperty("errors")[0].GetProperty("code").GetString());
            Assert.True(TrySampleEngineWorkingSet(), "The Engine exited before its final working-set sample.");
            long? osPeakWorkingSetBytes;
            long finalSampledPeakWorkingSetBytes;
            lock (workingSetSampleLock)
            {
                runningEngine.Refresh();
                var reportedOsPeakWorkingSetBytes = runningEngine.PeakWorkingSet64;
                osPeakWorkingSetBytes = reportedOsPeakWorkingSetBytes > 0
                    ? reportedOsPeakWorkingSetBytes
                    : null;
                if (osPeakWorkingSetBytes is long measuredOsPeakWorkingSetBytes)
                {
                    sampledPeakWorkingSetBytes = Math.Max(sampledPeakWorkingSetBytes, measuredOsPeakWorkingSetBytes);
                }

                finalSampledPeakWorkingSetBytes = sampledPeakWorkingSetBytes;
            }

            var workingSetGrowthBytes = Math.Max(0, finalSampledPeakWorkingSetBytes - baselineWorkingSetBytes);
            Assert.InRange(finalSampledPeakWorkingSetBytes, baselineWorkingSetBytes, MaximumEngineWorkingSetBytes);
            Assert.True(
                workingSetGrowthBytes <= MaximumEngineWorkingSetGrowthBytes,
                $"Measured {workingSetGrowthBytes} bytes from sampled peak {finalSampledPeakWorkingSetBytes} bytes and baseline {baselineWorkingSetBytes} bytes.");
            TestContext.Current.TestOutputHelper?.WriteLine(
                $"comparison target capacity: pages={pageCount}; maximumResponseBytes={maximumResponseBytes}; supported={emitted.Count}; unsupported=0; baselineWorkingSetBytes={baselineWorkingSetBytes}; sampledPeakWorkingSetBytes={finalSampledPeakWorkingSetBytes}; osPeakWorkingSetBytes={osPeakWorkingSetBytes?.ToString() ?? "unavailable"}; workingSetGrowthBytes={workingSetGrowthBytes}");

            bool TrySampleEngineWorkingSet()
            {
                lock (workingSetSampleLock)
                {
                    if (runningEngine.HasExited)
                    {
                        return false;
                    }

                    runningEngine.Refresh();
                    sampledPeakWorkingSetBytes = Math.Max(sampledPeakWorkingSetBytes, runningEngine.WorkingSet64);
                    return true;
                }
            }
        }
        finally
        {
            try
            {
                if (workingSetSamplerCancellation is not null)
                {
                    workingSetSamplerCancellation.Cancel();
                }

                if (workingSetSampler is not null)
                {
                    await workingSetSampler;
                }
            }
            finally
            {
                workingSetSamplerCancellation?.Dispose();
                if (engine is not null)
                {
                    await engine.DisposeAsync();
                }

                Directory.Delete(root, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Asynchronously samples the Engine working set until sampling stops or the Engine exits.
    /// </summary>
    /// <param name="trySample">
    ///     Samples the Engine and returns <see langword="true" /> while it remains available.
    /// </param>
    /// <param name="cancellationToken">
    ///     A token that stops background sampling without controlling the test or Engine process.
    /// </param>
    /// <returns>A task that represents the asynchronous sampling operation.</returns>
    private static async Task SampleWorkingSetAsync(Func<bool> trySample, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && trySample())
            {
                await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private static IReadOnlyList<string> CreateRefFixtures(string repository, string revision)
    {
        var expected = new List<string>();
        for (var index = 0; index < 360; index++)
        {
            var name = $"{index:D4}-quote-unicode-λ-" + new string('x', 130);
            var local = Path.Combine(repository, ".git", "refs", "heads", name);
            var remote = Path.Combine(repository, ".git", "refs", "remotes", "origin", name);
            Directory.CreateDirectory(Path.GetDirectoryName(local)!);
            Directory.CreateDirectory(Path.GetDirectoryName(remote)!);
            File.WriteAllText(local, revision + "\n");
            File.WriteAllText(remote, revision + "\n");
            expected.Add("refs/heads/" + name);
            expected.Add("refs/remotes/origin/" + name);
        }

        const string quotedName = "json-quote-\"-unicode-λ";
        ProtocolTestGit.Run(["-C", repository, "update-ref", "refs/heads/" + quotedName, revision]);
        ProtocolTestGit.Run(["-C", repository, "update-ref", "refs/remotes/origin/" + quotedName, revision]);
        expected.Add("refs/heads/" + quotedName);
        expected.Add("refs/remotes/origin/" + quotedName);
        return expected
            .OrderBy(name => name.StartsWith("refs/remotes/", StringComparison.Ordinal))
            .ThenBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    private static string Request(string requestId, string action, object parameters) => JsonSerializer.Serialize(new { protocolVersion = 1, requestId, action, parameters });
}
