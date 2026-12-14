using ChangeLens.Core.Analysis.ClaimChecking.Helpers;
using ChangeLens.Core.Analysis.Curation.Helpers;
using ChangeLens.Core.Analysis.Review.Helpers;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Infrastructure.IntegrationTests.ModelCompletion.Support;
using ChangeLens.Infrastructure.ModelCompletion.Helpers;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.ModelCompletion;

/// <summary>
///     Verifies the embedded structured-output schemas against the strict parsers they must serve.
/// </summary>
public sealed class ModelCompletionJsonSchemaTests
{
    [Theory]
    [InlineData(
        "{\"thesis\":{\"text\":\"The caller uses the service.\",\"evidenceNodeIds\":[\"n1\"]},\"tracks\":[{\"id\":\"t1\",\"title\":\"Shared service\",\"summary\":{\"text\":\"The caller delegates.\",\"evidenceNodeIds\":[\"n1\"]},\"shape\":\"ParticipantMap\",\"participants\":[{\"id\":\"caller\",\"name\":\"Caller\",\"role\":\"Invokes service\",\"changed\":true,\"evidenceNodeIds\":[\"n1\"]}],\"relationships\":[],\"orderedSteps\":[],\"purposes\":[]}],\"droppedNodeIds\":[]}")]
    [InlineData(
        "{\"type\":\"json_object\",\"thesis\":{\"text\":\"The caller uses the service.\",\"evidenceNodeIds\":[\"n1\"]},\"tracks\":[],\"droppedNodeIds\":[]}")]
    [InlineData("{\"thesis\":{\"text\":\"thesis\",\"evidenceNodeIds\":null},\"droppedNodeIds\":null}")]
    [InlineData(
        "{\"thesis\":{\"text\":\"The change updates the parser.\",\"evidenceNodeIds\":[\"n1\",\"n2\"]},\"tracks\":[{\"id\":\"t1\",\"title\":\"Parser flow\",\"summary\":{\"text\":\"The label caller adapts.\",\"evidenceNodeIds\":[\"n2\"]},\"shape\":\"ParticipantMap\",\"participants\":[{\"id\":\"label\",\"name\":\"label\",\"role\":\"Changed caller\",\"changed\":true,\"evidenceNodeIds\":[\"n2\"]},{\"id\":\"parser\",\"name\":\"parseName\",\"role\":\"Changed parser\",\"changed\":false,\"evidenceNodeIds\":[\"n1\"]}],\"relationships\":[{\"id\":\"label-invokes-parser\",\"fromParticipantId\":\"label\",\"toParticipantId\":\"parser\",\"kind\":\"invokes\",\"explanation\":\"The label function calls the parser.\",\"evidenceNodeIds\":[\"n1\",\"n2\"],\"matchEdgeIds\":[\"e1\"]}],\"orderedSteps\":[{\"text\":\"The parser rejects empty names.\",\"evidenceNodeIds\":[\"n1\"]}],\"purposes\":[{\"text\":\"Validate the input.\",\"evidenceNodeIds\":null}]}],\"droppedNodeIds\":[\"n3\"]}")]
    public void CurationSchemaAcceptsDocumentsTheParserAccepts(string document)
    {
        Assert.True(CuratorDraftJson.TryParse(document, out _, out var failureReason), failureReason);
        Assert.True(JsonSchemaDocumentValidator.IsValid(Schema(ModelCompletionResponseKind.Curation), document));
    }

    [Theory]
    [InlineData(
        "{\"findings\":[{\"id\":\"f1\",\"severity\":\"warning\",\"title\":\"A source defect\",\"trigger\":\"The concrete trigger is present.\",\"impact\":\"The operation returns the wrong result.\",\"fix\":\"Use the intended value.\",\"evidenceNodeIds\":[\"n1\"],\"anchor\":{\"nodeId\":\"n1\",\"lines\":\"source line\"}}]}")]
    [InlineData(
        "{\"type\":\"json_object\",\"findings\":[{\"id\":\"f1\",\"severity\":\"warning\",\"title\":\"A source defect\",\"trigger\":\"The concrete trigger is present.\",\"impact\":\"The operation returns the wrong result.\",\"fix\":\"Use the intended value.\",\"evidenceNodeIds\":[\"n1\"],\"anchor\":{\"nodeId\":\"n1\",\"lines\":\"source line\"}}]}")]
    [InlineData("{\"findings\":[]}")]
    [InlineData(
        "{\"findings\":[{\"id\":\"f1\",\"severity\":\"info\",\"title\":\"t\",\"trigger\":\"t\",\"impact\":\"i\",\"fix\":\"f\",\"evidenceNodeIds\":[\"n1\",\"n2\"],\"anchor\":{\"nodeId\":\"n1\",\"lines\":\"line\"},\"unquotedDependencies\":[\"left-pad\"]}]}")]
    public void ReviewSchemaAcceptsDocumentsTheParserAccepts(string document)
    {
        Assert.True(ReviewerDraftJson.TryParse(document, out _, out var failureReason), failureReason);
        Assert.True(JsonSchemaDocumentValidator.IsValid(Schema(ModelCompletionResponseKind.Review), document));
    }

    [Theory]
    [InlineData("{\"checks\":[{\"claimId\":\"track:t1:summary\",\"verdict\":\"Supported\",\"correctedKind\":null,\"focus\":null}]}")]
    [InlineData(
        "{\"checks\":[{\"claimId\":\"track:t1:summary\",\"verdict\":\"Supported\",\"correctedKind\":null,\"focus\":[{\"nodeId\":\"n1\",\"startLine\":12,\"endLine\":13},{\"nodeId\":\"n1\",\"startLine\":30,\"endLine\":31}]}]}")]
    [InlineData("{\"checks\":[{\"claimId\":\"c1\",\"verdict\":\"WrongKind\",\"correctedKind\":\"Relationship\"}]}")]
    [InlineData("{\"checks\":[{\"claimId\":\"c1\",\"verdict\":\"Unsupported\"}]}")]
    public void ClaimCheckingSchemaAcceptsDocumentsTheParserAccepts(string document)
    {
        IReadOnlySet<string> submittedClaimIds = new HashSet<string>(StringComparer.Ordinal) { "track:t1:summary", "c1" };

        Assert.True(CheckerJson.TryParse(document, submittedClaimIds, out _, out _, out var failureReason), failureReason);
        Assert.True(JsonSchemaDocumentValidator.IsValid(Schema(ModelCompletionResponseKind.ClaimChecking), document));
    }

    [Fact]
    public void ProbeSchemaAcceptsOnlyTheTrueAcknowledgement()
    {
        var schema = Schema(ModelCompletionResponseKind.Probe);

        Assert.True(JsonSchemaDocumentValidator.IsValid(schema, """{"ok":true}"""));
        Assert.False(JsonSchemaDocumentValidator.IsValid(schema, """{"ok":false}"""));
        Assert.False(JsonSchemaDocumentValidator.IsValid(schema, """{"ok":"true"}"""));
    }

    [Theory]
    [InlineData(ModelCompletionResponseKind.Probe, """{"ok":true}""")]
    [InlineData(
        ModelCompletionResponseKind.Curation,
        "{\"thesis\":{\"text\":\"thesis\",\"evidenceNodeIds\":[\"n1\"]},\"droppedNodeIds\":[]}")]
    [InlineData(ModelCompletionResponseKind.Review, "{\"findings\":[]}")]
    [InlineData(ModelCompletionResponseKind.ClaimChecking, "{\"checks\":[]}")]
    public void SchemasRejectAnExtraTopLevelProperty(ModelCompletionResponseKind kind, string document)
    {
        var withExtraProperty = "{\"extra\":true," + document[1..];

        Assert.False(JsonSchemaDocumentValidator.IsValid(Schema(kind), withExtraProperty));
    }

    [Theory]
    [InlineData(ModelCompletionResponseKind.Probe)]
    [InlineData(ModelCompletionResponseKind.Curation)]
    [InlineData(ModelCompletionResponseKind.Review)]
    [InlineData(ModelCompletionResponseKind.ClaimChecking)]
    public void SchemasForbidAdditionalPropertiesOnEveryObject(ModelCompletionResponseKind kind)
    {
        Assert.True(JsonSchemaDocumentValidator.AllObjectsForbidAdditionalProperties(Schema(kind)));
    }

    private static string Schema(ModelCompletionResponseKind kind) => ModelCompletionJsonSchemaCatalog.Get(kind);
}
