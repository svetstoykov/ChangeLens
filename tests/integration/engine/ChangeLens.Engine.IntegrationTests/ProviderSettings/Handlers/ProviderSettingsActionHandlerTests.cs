using System.Text.Json;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.IntegrationTests.ProviderSettings.Handlers.Support;
using ChangeLens.Engine.ProviderSettings.Constants;
using ChangeLens.Engine.ProviderSettings.Handlers;
using ChangeLens.Engine.ProviderSettings.Models;
using ChangeLens.Engine.Protocol.Constants;
using ChangeLens.Engine.Protocol.Models;
using ChangeLens.Engine.Protocol.Services;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings.Handlers;

/// <summary>
///     Verifies provider settings action handlers validate parameters strictly and preserve capability results and errors.
/// </summary>
public sealed class ProviderSettingsActionHandlerTests
{
    private const string RequestId = "provider-settings-handler";

    /// <summary>Verifies the get handler returns the capability result unchanged.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetHandler_ReturnsTheAbsentResult()
    {
        var service = new StubProviderSettingsService
        {
            GetResult = new ProviderSettingsGetResult("absent", null, null),
        };
        var handler = new ProviderSettingsGetHandler(service);

        var response = await handler.HandleAsync(
            CreateRequest(ProviderSettingsActionConstants.GetAction),
            TestContext.Current.CancellationToken);

        var result = Assert.IsType<ProtocolResultResponse<ProviderSettingsGetResult>>(response).Result;
        Assert.Equal("absent", result.State);
    }

    /// <summary>Verifies a capability failure keeps its stable code at the protocol boundary.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task GetHandler_PreservesTheStorageFailureCode()
    {
        var service = new StubProviderSettingsService
        {
            GetFailure = OperationError.ExternalDependencyFailure(
                "The provider profile file could not be accessed.",
                ProviderSettingsErrorCode.StorageFailed),
        };
        var handler = new ProviderSettingsGetHandler(service);

        var response = await handler.HandleAsync(
            CreateRequest(ProviderSettingsActionConstants.GetAction),
            TestContext.Current.CancellationToken);

        var error = Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors);
        Assert.Equal(ProviderSettingsErrorCode.StorageFailed, error.Code);
    }

    /// <summary>Verifies the models handler requires parameters and forwards the provider.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ModelsHandler_RequiresAndForwardsTheProvider()
    {
        var service = new StubProviderSettingsService
        {
            ModelsResult = new ProviderSettingsModelsResult([], true),
        };
        var handler = new ProviderSettingsModelsHandler(service, new EngineProtocolSerializer());

        var missing = await handler.HandleAsync(
            CreateRequest(ProviderSettingsActionConstants.ModelsAction),
            TestContext.Current.CancellationToken);
        var forwarded = await handler.HandleAsync(
            CreateRequest(
                ProviderSettingsActionConstants.ModelsAction,
                JsonSerializer.SerializeToElement(new { provider = ProviderSettingsConstants.DeepSeekProvider })),
            TestContext.Current.CancellationToken);

        Assert.Equal(
            EngineErrorCode.InvalidRequest,
            Assert.Single(Assert.IsType<ProtocolErrorResponse>(missing).Errors).Code);
        Assert.Equal(ProviderSettingsConstants.DeepSeekProvider, service.ListedProvider);
        Assert.IsType<ProtocolResultResponse<ProviderSettingsModelsResult>>(forwarded);
    }

    /// <summary>Verifies an unknown request property is rejected before the service is called.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveHandler_RejectsAnUnknownProperty()
    {
        var service = new StubProviderSettingsService();
        var handler = new ProviderSettingsTestAndSaveHandler(service, new EngineProtocolSerializer());
        var parameters = JsonSerializer.SerializeToElement(new
        {
            expectedRevision = (string?)null,
            proposedRevision = "rev-local-0123456789",
            provider = "local",
            connection = "local",
            model = "qwen2.5-coder",
            contextWindowTokens = 128000,
            maxOutputTokens = 8192,
            port = 11434,
            unexpected = true,
        });

        var response = await handler.HandleAsync(
            CreateRequest(ProviderSettingsActionConstants.TestAndSaveAction, parameters),
            TestContext.Current.CancellationToken);

        var error = Assert.Single(Assert.IsType<ProtocolErrorResponse>(response).Errors);
        Assert.Equal(EngineErrorCode.InvalidRequest, error.Code);
        Assert.False(service.TestAndSaveCalled);
    }

    /// <summary>Verifies the test-and-save handler forwards every field, including the key handling.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task TestAndSaveHandler_ForwardsTheCompleteRequest()
    {
        var service = new StubProviderSettingsService();
        var handler = new ProviderSettingsTestAndSaveHandler(service, new EngineProtocolSerializer());
        var parameters = JsonSerializer.SerializeToElement(new
        {
            expectedRevision = "rev-deepseek-0123456789",
            proposedRevision = "rev-deepseek-9876543210",
            provider = "deepseek",
            connection = "apiKey",
            model = "deepseek-chat",
            contextWindowTokens = 128000,
            maxOutputTokens = 8192,
            inputLimitTokens = 100000,
            key = new { mode = "replace", apiKey = "sk-test-SENTINEL-0007" },
        });

        await handler.HandleAsync(
            CreateRequest(ProviderSettingsActionConstants.TestAndSaveAction, parameters),
            TestContext.Current.CancellationToken);

        var forwarded = Assert.IsType<ProviderSettingsTestAndSaveParameters>(service.LastTestAndSave);
        Assert.Equal("rev-deepseek-0123456789", forwarded.ExpectedRevision);
        Assert.Equal("rev-deepseek-9876543210", forwarded.ProposedRevision);
        Assert.Equal(ProviderSettingsConstants.DeepSeekProvider, forwarded.Provider);
        Assert.Equal(ProviderSettingsConstants.ApiKeyConnection, forwarded.Connection);
        Assert.Equal("deepseek-chat", forwarded.Model);
        Assert.Equal(128_000, forwarded.ContextWindowTokens);
        Assert.Equal(8_192, forwarded.MaxOutputTokens);
        Assert.Equal(100_000, forwarded.InputLimitTokens);
        Assert.NotNull(forwarded.Key);
        Assert.Equal("replace", forwarded.Key.Mode);
        Assert.Equal("sk-test-SENTINEL-0007", forwarded.Key.ApiKey);
    }

    /// <summary>Verifies the remove handler forwards the expected revision.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task RemoveHandler_ForwardsTheExpectedRevision()
    {
        var service = new StubProviderSettingsService();
        var handler = new ProviderSettingsRemoveHandler(service, new EngineProtocolSerializer());

        await handler.HandleAsync(
            CreateRequest(
                ProviderSettingsActionConstants.RemoveAction,
                JsonSerializer.SerializeToElement(new { expectedRevision = "rev-local-0123456789" })),
            TestContext.Current.CancellationToken);

        Assert.Equal("rev-local-0123456789", service.RemovedRevision);
    }

    private static EngineProtocolRequest CreateRequest(string action, JsonElement parameters = default) => new()
    {
        ProtocolVersion = EngineProtocolConstants.CurrentVersion,
        RequestId = RequestId,
        Action = action,
        Parameters = parameters,
    };
}
