using System.Text.Json;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Protocol;

/// <summary>
///     Verifies that the real Engine process routes every approved protocol action to an implementation.
/// </summary>
/// <remarks>
///     The action names are written literally so this test is an independent catalog of the approved protocol action
///     set rather than a restatement of the production registrations it is meant to check.
/// </remarks>
[Collection(typeof(EngineProcessCollection))]
public sealed class EngineActionRoutingTests
{
    /// <summary>
    ///     Verifies that an approved action is never reported as unknown and never fails unexpectedly.
    /// </summary>
    /// <param name="action">The approved protocol action name.</param>
    /// <param name="isPayloadFree">
    ///     <see langword="true" /> when the action carries no payload and therefore reaches its local-state-backed
    ///     capability even when the request omits parameters, as this test does.
    /// </param>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("repositories.open", false)]
    [InlineData("repositories.restoreLast", true)]
    [InlineData("repositories.listRecent", true)]
    [InlineData("repositories.removeRecent", false)]
    [InlineData("comparisons.listTargets", false)]
    [InlineData("comparisons.prepare", false)]
    [InlineData("comparisons.checkFreshness", false)]
    [InlineData("comparisons.checkRemoteBaseline", false)]
    [InlineData("comparisons.refreshRemoteBaseline", false)]
    [InlineData("engine.checkStatus", true)]
    [InlineData("preferences.getColorTheme", true)]
    [InlineData("preferences.setColorTheme", false)]
    [InlineData("analysis.start", false)]
    [InlineData("analysis.getActive", false)]
    [InlineData("analysis.getLast", false)]
    [InlineData("analysis.pollRun", false)]
    [InlineData("analysis.cancel", false)]
    [InlineData("analysis.listChangedFiles", false)]
    [InlineData("analysis.getFileContent", false)]
    [InlineData("analysis.listRuns", false)]
    [InlineData("analysis.deleteRun", false)]
    [InlineData("providerSettings.get", true)]
    [InlineData("providerSettings.models", false)]
    [InlineData("providerSettings.testAndSave", false)]
    [InlineData("providerSettings.remove", false)]
    public async Task EngineRoutesEveryApprovedActionToAnImplementation(string action, bool isPayloadFree)
    {
        await using var engine = ProtocolTestEngine.Start();

        await engine.StandardInput.WriteLineAsync(
            $"{{\"protocolVersion\":1,\"requestId\":\"routing\",\"action\":\"{action}\"}}");
        using var response = await engine.ReadResponseAsync();

        var root = response.RootElement;
        Assert.Equal("routing", root.GetProperty("requestId").GetString());

        var codes = root.GetProperty("type").GetString() == "error"
            ? root.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!).ToArray()
            : Array.Empty<string>();

        Assert.DoesNotContain("protocol.unknownAction", codes);
        Assert.DoesNotContain("engine.unexpectedFailure", codes);

        if (isPayloadFree)
        {
            Assert.DoesNotContain("localState.unavailable", codes);
        }
    }
}
