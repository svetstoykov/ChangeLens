using System.Text.Json;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Handlers;
using ChangeLens.Engine.AnalysisRuns.Models;
using ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers.Support;
using ChangeLens.Engine.IntegrationTests.Support;
using ChangeLens.Engine.Protocol.Constants;
using ChangeLens.Engine.Protocol.Models;
using ChangeLens.Engine.Protocol.Services;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.AnalysisRuns.Handlers;

/// <summary>Verifies the analysis-getFileContent protocol action mapping and reply-size ceiling.</summary>
public sealed class AnalysisGetFileContentHandlerTests
{
    private const string CitedObjectId = "0123456789abcdef0123456789abcdef01234567";
    private static readonly Guid RunId = Guid.Parse("0198a1b2-3c4d-4e5f-8a9b-0123456789ab");

    /// <summary>Asynchronously verifies a request without parameters is rejected as invalid.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MissingParametersReturnsInvalidRequest()
    {
        var service = new StubRunFileAccessService();
        var request = new EngineProtocolRequest { ProtocolVersion = 1, RequestId = "file-1", Action = AnalysisActionConstants.GetFileContentAction };

        var response = await CreateHandler(service).HandleAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Empty(service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies a missing or unknown parameter is rejected by the strict parameter model.</summary>
    /// <param name="parametersJson">The parameters JSON.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("""{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","path":"a.cs"}""")]
    [InlineData("""{"runId":"0198a1b2-3c4d-4e5f-8a9b-0123456789ab","path":"a.cs","side":"after","extra":true}""")]
    public async Task InvalidParameterShapeReturnsInvalidRequest(string parametersJson)
    {
        var response = await CreateHandler(new StubRunFileAccessService())
            .HandleAsync(CreateRequest(parametersJson), TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies an unapproved side is rejected without calling the service.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnapprovedSideReturnsInvalidRequestWithoutCallingService()
    {
        var service = new StubRunFileAccessService();

        var response = await CreateHandler(service)
            .HandleAsync(CreateRequest(Parameters("a.cs", "both")), TestContext.Current.CancellationToken);

        Assert.Equal(EngineErrorCode.InvalidRequest, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Empty(service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies a malformed run identifier maps to unknown run without calling the service.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MalformedRunIdReturnsUnknownRunWithoutCallingService()
    {
        var service = new StubRunFileAccessService();

        var response = await CreateHandler(service).HandleAsync(
            CreateRequest("""{"runId":"not-a-guid","path":"a.cs","side":"after"}"""), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.UnknownRun, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Empty(service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies service failures keep their stable codes.</summary>
    /// <param name="code">The stable service error code.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(AnalysisErrorCode.UnknownRun)]
    [InlineData(AnalysisErrorCode.RunNotCompleted)]
    public async Task ServiceFailureIsForwardedWithItsCode(string code)
    {
        var service = new StubRunFileAccessService(read: (_, _, _, _) => Task.FromResult<Result<RunFileContent>>(
            OperationError.NotFound("failure", code)));

        var response = await CreateHandler(service).HandleAsync(CreateRequest(Parameters("a.cs", "after")), TestContext.Current.CancellationToken);

        Assert.Equal(code, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Single(service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies an available after side maps every field to its wire value.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AvailableAfterSideMapsEveryField()
    {
        var content = new RunFileContent(
            "new.cs", "old.cs", SnapshotChangeCategory.Renamed, RunFileSide.After, RunFileState.Available, "line one\nline two", 1,
            [new RunLineRange(2, 2)], true);

        var result = await ReadAsync(content);

        Assert.Equal("new.cs", result.Path);
        Assert.Equal("old.cs", result.PreviousPath);
        Assert.Equal("renamed", result.Status);
        Assert.Equal("after", result.Side);
        Assert.Equal("available", result.State);
        Assert.Equal("line one\nline two", result.Text);
        Assert.Equal(1, result.RedactedLineCount);
        Assert.Equal(new AnalysisLineRangeResult(2, 2), Assert.Single(result.ChangedLines!));
        Assert.True(result.ExceededAnalysisBlobLimit);
    }

    /// <summary>Asynchronously verifies every non-available state maps to its wire value with no text.</summary>
    /// <param name="state">The Core file state.</param>
    /// <param name="wire">The expected wire value.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(RunFileState.Absent, "absent")]
    [InlineData(RunFileState.Withheld, "withheld")]
    [InlineData(RunFileState.Binary, "binary")]
    [InlineData(RunFileState.TooLarge, "tooLarge")]
    [InlineData(RunFileState.Unavailable, "unavailable")]
    public async Task NonAvailableStateMapsToWireValue(RunFileState state, string wire)
    {
        var content = new RunFileContent("a.cs", null, SnapshotChangeCategory.Modified, RunFileSide.Before, state, null, 0, null, false);

        var result = await ReadAsync(content);

        Assert.Equal(wire, result.State);
        Assert.Equal("before", result.Side);
        Assert.Null(result.Text);
        Assert.Null(result.ChangedLines);
    }

    /// <summary>Asynchronously verifies a cited unchanged file reports the unchanged status.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnchangedFileMapsToUnchangedStatus()
    {
        var content = new RunFileContent("c.cs", null, null, RunFileSide.After, RunFileState.Available, "x", 0, [], false);

        var result = await ReadAsync(content);

        Assert.Equal("unchanged", result.Status);
    }

    /// <summary>Asynchronously verifies a path outside the manifest resolves through a matching reading-model citation.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PathOutsideManifestResolvesThroughReadingModelCitation()
    {
        var service = new StubRunFileAccessService(read: (_, path, side, cited) => Task.FromResult(cited is null
            ? Result.Fail<RunFileContent>(OperationError.NotFound("missing", AnalysisErrorCode.FileNotInRun))
            : Result.Success(new RunFileContent(path, null, null, side, RunFileState.Available, "cited", 0, [], false))));

        var response = await CreateHandler(service, CreateProjection()).HandleAsync(
            CreateRequest(Parameters("src/Name.cs", "after")), TestContext.Current.CancellationToken);

        var result = Assert.IsType<ProtocolResultResponse<AnalysisFileContentResult>>(response).Result;
        Assert.Equal("unchanged", result.Status);
        Assert.Equal("cited", result.Text);
        Assert.Equal([null, CitedObjectId], service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies a path outside the manifest resolves through a matching related-test file on the after side.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PathOutsideManifestResolvesThroughRelatedTestFileOnAfterSide()
    {
        var service = new StubRunFileAccessService(read: (_, path, side, cited) => Task.FromResult(cited is null
            ? Result.Fail<RunFileContent>(OperationError.NotFound("missing", AnalysisErrorCode.FileNotInRun))
            : Result.Success(new RunFileContent(path, null, null, side, RunFileState.Available, "linked test", 0, [], false))));

        var response = await CreateHandler(service, CreateProjection("analysis-poll-run.structural-partial.result.json")).HandleAsync(
            CreateRequest(Parameters("tests/NameTests.cs", "after")), TestContext.Current.CancellationToken);

        var result = Assert.IsType<ProtocolResultResponse<AnalysisFileContentResult>>(response).Result;
        Assert.Equal("unchanged", result.Status);
        Assert.Equal("linked test", result.Text);
        Assert.Equal([null, "0123456789abcdef0123456789abcdef01234567"], service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies a related-test path is not served on the before side.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task RelatedTestFilePathOnBeforeSideReturnsFileNotInRun()
    {
        var service = new StubRunFileAccessService(read: (_, _, _, _) => Task.FromResult(
            Result.Fail<RunFileContent>(OperationError.NotFound("missing", AnalysisErrorCode.FileNotInRun))));

        var response = await CreateHandler(service, CreateProjection("analysis-poll-run.structural-partial.result.json")).HandleAsync(
            CreateRequest(Parameters("tests/NameTests.cs", "before")), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.FileNotInRun, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Equal([null], service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies a path without a matching citation keeps the file-not-in-run error.</summary>
    /// <param name="path">The requested path.</param>
    /// <param name="side">The requested side.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("src/Other.cs", "after")]
    [InlineData("src/Name.cs", "before")]
    public async Task PathWithoutMatchingCitationReturnsFileNotInRun(string path, string side)
    {
        var service = new StubRunFileAccessService(read: (_, _, _, _) => Task.FromResult(
            Result.Fail<RunFileContent>(OperationError.NotFound("missing", AnalysisErrorCode.FileNotInRun))));

        var response = await CreateHandler(service, CreateProjection()).HandleAsync(
            CreateRequest(Parameters(path, side)), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.FileNotInRun, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
        Assert.Equal([null], service.ReadCitedObjectIds);
    }

    /// <summary>Asynchronously verifies a run without a stored reading model keeps the file-not-in-run error.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task RunWithoutReadingModelReturnsFileNotInRun()
    {
        var service = new StubRunFileAccessService(read: (_, _, _, _) => Task.FromResult(
            Result.Fail<RunFileContent>(OperationError.NotFound("missing", AnalysisErrorCode.FileNotInRun))));

        var response = await CreateHandler(service).HandleAsync(
            CreateRequest(Parameters("src/Name.cs", "after")), TestContext.Current.CancellationToken);

        Assert.Equal(AnalysisErrorCode.FileNotInRun, Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors).Code);
    }

    /// <summary>Asynchronously verifies text that JSON escaping expands above the ceiling becomes a text-free tooLarge reply.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TextWhoseSerializedFormExceedsTheCeilingBecomesTooLarge()
    {
        var text = new string('\u0001', AnalysisRunLimits.FileAccessMaximumTextBytes / 2);
        Assert.True(text.Length < AnalysisRunLimits.FileAccessMaximumTextBytes);
        var content = new RunFileContent(
            "a.cs", null, SnapshotChangeCategory.Added, RunFileSide.After, RunFileState.Available, text, 3, [new RunLineRange(1, 1)], true);

        var result = await ReadAsync(content);

        Assert.Equal("tooLarge", result.State);
        Assert.Null(result.Text);
        Assert.Null(result.ChangedLines);
        Assert.Equal(0, result.RedactedLineCount);
        Assert.True(result.ExceededAnalysisBlobLimit);
    }

    /// <summary>Asynchronously verifies text below the serialized ceiling is returned unchanged.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TextWithinTheSerializedCeilingIsReturned()
    {
        var text = new string('a', AnalysisRunLimits.FileAccessMaximumTextBytes);
        var content = new RunFileContent("a.cs", null, SnapshotChangeCategory.Added, RunFileSide.After, RunFileState.Available, text, 0, [], true);

        var result = await ReadAsync(content);

        Assert.Equal("available", result.State);
        Assert.Equal(text, result.Text);
    }

    private static async Task<AnalysisFileContentResult> ReadAsync(RunFileContent content)
    {
        var service = new StubRunFileAccessService(read: (_, _, _, _) => Task.FromResult(Result.Success(content)));

        var response = await CreateHandler(service).HandleAsync(
            CreateRequest(Parameters(content.Path, content.Side == RunFileSide.After ? "after" : "before")),
            TestContext.Current.CancellationToken);

        return Assert.IsType<ProtocolResultResponse<AnalysisFileContentResult>>(response).Result;
    }

    private static AnalysisGetFileContentHandler CreateHandler(StubRunFileAccessService service, AnalysisReadingProjection? projection = null) =>
        new(
            service,
            new StubAnalysisRunCoordinator(
                readingProjection: projection is null
                    ? null
                    : (_, _) => Task.FromResult(Result.Success<AnalysisReadingProjection?>(projection))),
            new EngineProtocolSerializer());

    private static AnalysisReadingProjection CreateProjection(string fixtureName = "analysis-poll-run.completed-with-reading-model.result.json")
    {
        var path = Path.Combine(RepositoryPaths.EngineProtocolV1, "fixtures", fixtureName);
        using var fixture = JsonDocument.Parse(File.ReadAllText(path));
        var result = fixture.RootElement.GetProperty("result");
        return new AnalysisReadingProjection(
            result.GetProperty("readingModel").GetRawText(),
            result.GetProperty("validationRemovals").GetRawText());
    }

    private static string Parameters(string path, string side) =>
        JsonSerializer.Serialize(new { runId = RunId, path, side });

    private static EngineProtocolRequest CreateRequest(string parametersJson) => new()
    {
        ProtocolVersion = EngineProtocolConstants.CurrentVersion,
        RequestId = "file-1",
        Action = AnalysisActionConstants.GetFileContentAction,
        Parameters = JsonDocument.Parse(parametersJson).RootElement.Clone(),
    };
}
