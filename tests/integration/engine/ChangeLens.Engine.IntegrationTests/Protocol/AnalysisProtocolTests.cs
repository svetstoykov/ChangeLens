using System.Text.Json;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol;

/// <summary>
///     Verifies analysis orchestration through the real newline-delimited Engine process boundary.
/// </summary>
[Collection(typeof(EngineProcessCollection))]
public sealed class AnalysisProtocolTests
{
    /// <summary>Asynchronously verifies an accepted run ends failed without a configured model provider.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task StartPollAndObserveTerminalFailureWithoutAConfiguredModelProvider()
    {
        using var repository = TemporaryGitRepository.CreateUnborn();
        repository.CommitFileToTarget("a.txt", "content");
        using var logDirectory = new TemporaryDirectory();
        await using var engine = await ProtocolTestEngine.StartAsync(logDirectory.DirectoryPath);
        await engine.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await engine.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);

        using var startResponse = await engine.SendAsync(
            "analysis.start",
            "analysis-start-1",
            JsonSerializer.Serialize(
                new
                {
                    path = repository.RootPath,
                    target = repository.DefaultTarget,
                    freshnessToken,
                }));
        var startResult = ProtocolResponseAssertions.AssertResultEnvelope(startResponse, "analysis-start-1");
        ProtocolResponseAssertions.AssertExactProperties(startResult, "state", "runId", "requestedAt");
        Assert.Equal("accepted", startResult.GetProperty("state").GetString());
        var runId = startResult.GetProperty("runId").GetString()!;

        using var terminal = await engine.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(10));

        var terminalResult = terminal.RootElement.GetProperty("result");
        Assert.Equal("failed", terminalResult.GetProperty("state").GetString());
        var terminalSummary = terminalResult.GetProperty("terminal");
        ProtocolResponseAssertions.AssertExactProperties(terminalSummary, "kind", "terminalAt", "failureCode");
        Assert.Equal("failed", terminalSummary.GetProperty("kind").GetString());
        Assert.Equal("modelCompletion.notConfigured", terminalSummary.GetProperty("failureCode").GetString());
        Assert.Equal(JsonValueKind.Null, terminalResult.GetProperty("readingModel").ValueKind);
        Assert.Equal(JsonValueKind.Null, terminalResult.GetProperty("validationRemovals").ValueKind);
        Assert.Contains(
            terminalResult.GetProperty("facts").EnumerateArray(),
            fact => fact.GetProperty("kind").GetString() == "changedFilesCaptured");

        engine.StandardInput.Close();
        await engine.WaitForExitAsync();
        var logFile = Assert.Single(Directory.GetFiles(logDirectory.DirectoryPath, "changelens-engine-*.log"));
        var log = await File.ReadAllTextAsync(logFile, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(repository.RootPath, EngineLogEntries.InformationAndAbove(log), StringComparison.Ordinal);
    }

    /// <summary>
    ///     Asynchronously analyzes a non-checked-out source without changing the checkout, branch, or working tree.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task SourceAnalysisDoesNotTouchCheckoutOrWorkingTree()
    {
        const string source = "refs/heads/feature";
        const string target = "refs/remotes/origin/main";
        using var repository = new TemporaryGitRepository();
        repository.CreateLocalBranch("feature");
        repository.CheckoutBranch("feature");
        repository.CommitFile("feature.txt", "feature\n", "feature work");
        var featureRevision = repository.Revision;
        repository.CheckoutBranch("main");
        repository.CreateRemoteTrackingBranch("origin", "main");
        repository.WriteFile("fixture.txt", "dirty working tree\n");
        repository.WriteFile("untracked.txt", "untracked\n");
        var before = CaptureCheckoutState(repository.RootPath);
        using var logDirectory = new TemporaryDirectory();
        await using var engine = await ProtocolTestEngine.StartAsync(logDirectory.DirectoryPath);
        await engine.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await engine.PrepareFreshnessTokenAsync(repository.RootPath, target, source);

        using var startResponse = await engine.SendAsync(
            "analysis.start",
            "analysis-start-source",
            JsonSerializer.Serialize(new
            {
                path = repository.RootPath,
                target,
                source,
                freshnessToken,
            }));
        var startResult = ProtocolResponseAssertions.AssertResultEnvelope(startResponse, "analysis-start-source");
        Assert.Equal("accepted", startResult.GetProperty("state").GetString());
        var runId = startResult.GetProperty("runId").GetString()!;

        using var terminal = await engine.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(10));
        var terminalResult = terminal.RootElement.GetProperty("result");
        var comparison = terminalResult.GetProperty("comparison");
        Assert.Equal(source, comparison.GetProperty("source").GetString());
        Assert.Equal(
            featureRevision,
            terminalResult.GetProperty("repository").GetProperty("head").GetString());
        Assert.NotEqual(JsonValueKind.Null, terminalResult.GetProperty("capturedAt").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, terminalResult.GetProperty("snapshotId").ValueKind);

        var after = CaptureCheckoutState(repository.RootPath);
        Assert.Equal(before.HeadRevision, after.HeadRevision);
        Assert.Equal(before.Branch, after.Branch);
        Assert.Equal(before.PorcelainStatus, after.PorcelainStatus);
    }

    /// <summary>Asynchronously verifies stale comparison facts are rejected without allocating a run.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task StaleComparisonAtAcceptanceReturnsRejectedStaleWithoutARun()
    {
        using var repository = TemporaryGitRepository.CreateUnborn();
        repository.CommitFileToTarget("a.txt", "content");
        using var logDirectory = new TemporaryDirectory();
        await using var engine = await ProtocolTestEngine.StartAsync(logDirectory.DirectoryPath);
        await engine.OpenRepositoryAsync(repository.RootPath);

        using var response = await engine.SendAsync(
            "analysis.start",
            "analysis-start-stale",
            JsonSerializer.Serialize(
                new
                {
                    path = repository.RootPath,
                    target = repository.DefaultTarget,
                    freshnessToken = new string('0', 64),
                }));
        var result = ProtocolResponseAssertions.AssertResultEnvelope(response, "analysis-start-stale");
        ProtocolResponseAssertions.AssertExactProperties(result, "state");

        Assert.Equal("rejectedStale", result.GetProperty("state").GetString());
    }

    /// <summary>Asynchronously verifies a well-formed unknown run identifier maps to the stable unknown-run error.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnknownRunIdReturnsUnknownRunError()
    {
        using var logDirectory = new TemporaryDirectory();
        await using var engine = await ProtocolTestEngine.StartAsync(logDirectory.DirectoryPath);

        using var response = await engine.SendAsync(
            "analysis.pollRun",
            "analysis-poll-unknown",
            """{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab"}""");

        var errors = ProtocolResponseAssertions.AssertErrorEnvelope(response, "analysis-poll-unknown");
        var error = Assert.Single(errors.EnumerateArray());
        ProtocolResponseAssertions.AssertExactProperties(error, "type", "code", "message");
        Assert.Equal("analysis.unknownRun", error.GetProperty("code").GetString());
    }

    /// <summary>Asynchronously verifies both file-access actions map a well-formed unknown run to the stable unknown-run error.</summary>
    /// <param name="action">The file-access action name.</param>
    /// <param name="parametersJson">The action parameters.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("analysis.listChangedFiles", """{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab"}""")]
    [InlineData("analysis.getFileContent", """{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","path":"a.cs","side":"after"}""")]
    public async Task FileAccessActionsReturnUnknownRunErrorForUnknownRun(string action, string parametersJson)
    {
        using var logDirectory = new TemporaryDirectory();
        await using var engine = await ProtocolTestEngine.StartAsync(logDirectory.DirectoryPath);

        using var response = await engine.SendAsync(action, "analysis-file-unknown", parametersJson);

        var errors = ProtocolResponseAssertions.AssertErrorEnvelope(response, "analysis-file-unknown");
        var error = Assert.Single(errors.EnumerateArray());
        ProtocolResponseAssertions.AssertExactProperties(error, "type", "code", "message");
        Assert.Equal("analysis.unknownRun", error.GetProperty("code").GetString());
    }

    /// <summary>Asynchronously verifies file access on a failed run reports the run as not completed.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FileAccessOnAFailedRunReturnsRunNotCompleted()
    {
        using var repository = TemporaryGitRepository.CreateUnborn();
        repository.CommitFileToTarget("a.txt", "content");
        using var logDirectory = new TemporaryDirectory();
        await using var engine = await ProtocolTestEngine.StartAsync(logDirectory.DirectoryPath);
        await engine.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await engine.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        using var startResponse = await engine.SendAsync(
            "analysis.start",
            "analysis-start-file",
            JsonSerializer.Serialize(new { path = repository.RootPath, target = repository.DefaultTarget, freshnessToken }));
        var runId = ProtocolResponseAssertions.AssertResultEnvelope(startResponse, "analysis-start-file").GetProperty("runId").GetString()!;
        using var terminal = await engine.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(10));
        Assert.Equal("failed", terminal.RootElement.GetProperty("result").GetProperty("state").GetString());

        using var response = await engine.SendAsync("analysis.listChangedFiles", "analysis-list-failed", JsonSerializer.Serialize(new { runId }));

        var errors = ProtocolResponseAssertions.AssertErrorEnvelope(response, "analysis-list-failed");
        Assert.Equal("analysis.runNotCompleted", Assert.Single(errors.EnumerateArray()).GetProperty("code").GetString());
    }

    private static (string HeadRevision, string Branch, string PorcelainStatus) CaptureCheckoutState(string repositoryPath)
    {
        var head = TemporaryGitRepository.RunGit(["-C", repositoryPath, "rev-parse", "--verify", "HEAD"]);
        var branch = TemporaryGitRepository.RunGit(["-C", repositoryPath, "symbolic-ref", "--quiet", "--short", "HEAD"]);
        var status = TemporaryGitRepository.RunGit(
            ["-C", repositoryPath, "status", "--porcelain=v1", "--untracked-files=all"]);
        Assert.Equal(0, head.ExitCode);
        Assert.Equal(0, branch.ExitCode);
        Assert.Equal(0, status.ExitCode);
        return (head.StandardOutput.Trim(), branch.StandardOutput.Trim(), status.StandardOutput);
    }
}
