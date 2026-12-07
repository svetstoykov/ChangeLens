using ChangeLens.Engine.Analysis.ReadingModel.Helpers;
using ChangeLens.Engine.Analysis.ReadingModel.Models;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.Protocol.Services;
using ChangeLens.Core.Results.Models;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Analysis.ReadingModel;

/// <summary>
///     Verifies stored reading models written before structural evidence existed upgrade to the empty shape and remain
///     strictly readable.
/// </summary>
public sealed class StoredReadingModelUpgraderTests
{
    /// <summary>Verifies an old model gains an empty <c>notAnalyzed</c> structural section and still deserializes.</summary>
    [Fact]
    public void PreStructuralModelUpgradesToEmptyNotAnalyzedSection()
    {
        const string stored = """
            {"thesis":null,"areas":[],"citations":[],"evidence":[],"limitations":[],"omissionSummaries":[],"assurances":[],"findings":[],"review":{"status":"notRun","recommendation":null,"withheldCount":0,"failureReason":null}}
            """;

        var upgraded = StoredReadingModelUpgrader.Upgrade(stored);
        var result = new EngineProtocolSerializer().DeserializeDocument<ReadingModelResult>(
            upgraded, OperationError.InternalError("unreadable", AnalysisProtocolErrorCode.UnreadableReadingModel));

        Assert.True(result.IsSuccess);
        var structural = result.Data!.Structural;
        Assert.Equal("notAnalyzed", structural.Status);
        Assert.Equal(0, structural.UnsupportedChangedFileCount);
        Assert.Empty(structural.RepositoryProfile.Ecosystems);
        Assert.Empty(structural.RepositoryProfile.Markers);
        Assert.Empty(structural.CitationSymbols);
        Assert.Equal(0, structural.RelatedTests.TotalLinkedFiles);
        Assert.Equal(0, structural.RelatedTests.TotalLinkedCases);
        Assert.False(structural.RelatedTests.Truncated);
        Assert.Empty(structural.RelatedTests.Files);
    }

    /// <summary>Verifies a modern model that already carries structural evidence is returned unchanged.</summary>
    [Fact]
    public void CurrentModelIsReturnedUnchanged()
    {
        const string stored = """
            {"thesis":null,"areas":[],"citations":[],"evidence":[],"limitations":[],"omissionSummaries":[],"assurances":[],"findings":[],"review":{"status":"notRun","recommendation":null,"withheldCount":0,"failureReason":null},"structural":{"status":"notAnalyzed","unsupportedChangedFileCount":0,"repositoryProfile":{"ecosystems":[],"markers":[]},"citationSymbols":[],"relatedTests":{"totalLinkedFiles":0,"totalLinkedCases":0,"truncated":false,"files":[]}}}
            """;

        Assert.Equal(stored, StoredReadingModelUpgrader.Upgrade(stored));
    }
}
