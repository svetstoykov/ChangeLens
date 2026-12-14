using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.ProviderSettings.Interfaces;
using ChangeLens.Engine.ProviderSettings.Models;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings.Handlers.Support;

/// <summary>
///     Provides caller-selected provider settings results and records forwarded requests for action-handler tests.
/// </summary>
internal sealed class StubProviderSettingsService : IProviderSettingsService
{
    /// <summary>Gets or sets the get result.</summary>
    internal ProviderSettingsGetResult GetResult { get; set; } =
        new("absent", null, null);

    /// <summary>Gets or sets the get failure, or <see langword="null" /> for success.</summary>
    internal OperationError? GetFailure { get; set; }

    /// <summary>Gets or sets the models result.</summary>
    internal ProviderSettingsModelsResult ModelsResult { get; set; } = new([], true);

    /// <summary>Gets or sets the saved result.</summary>
    internal ProviderSettingsSavedResult TestAndSaveResult { get; set; } = new(
        "saved",
        new ProviderProfileSummary(
            "rev-local-0123456789",
            "local",
            "local",
            "qwen2.5-coder",
            128_000,
            8_192,
            null,
            11434,
            false,
            "http://127.0.0.1:11434/v1"));

    /// <summary>Gets or sets the removed result.</summary>
    internal ProviderSettingsRemovedResult RemoveResult { get; set; } = new("removed");

    /// <summary>Gets the last provider passed to the models operation.</summary>
    internal string? ListedProvider { get; private set; }

    /// <summary>Gets a value indicating whether test-and-save was called.</summary>
    internal bool TestAndSaveCalled { get; private set; }

    /// <summary>Gets the last test-and-save parameters.</summary>
    internal ProviderSettingsTestAndSaveParameters? LastTestAndSave { get; private set; }

    /// <summary>Gets the last expected revision passed to remove.</summary>
    internal string? RemovedRevision { get; private set; }

    /// <inheritdoc />
    public Task<Result<ProviderSettingsGetResult>> GetAsync(CancellationToken cancellationToken) =>
        Task.FromResult(this.GetFailure is null
            ? Result.Success(this.GetResult)
            : Result.Fail<ProviderSettingsGetResult>(this.GetFailure));

    /// <inheritdoc />
    public Result<ProviderSettingsModelsResult> ListModels(string? provider)
    {
        this.ListedProvider = provider;
        return Result.Success(this.ModelsResult);
    }

    /// <inheritdoc />
    public Task<Result<ProviderSettingsSavedResult>> TestAndSaveAsync(
        ProviderSettingsTestAndSaveParameters parameters,
        CancellationToken cancellationToken)
    {
        this.TestAndSaveCalled = true;
        this.LastTestAndSave = parameters;
        return Task.FromResult(Result.Success(this.TestAndSaveResult));
    }

    /// <inheritdoc />
    public Task<Result<ProviderSettingsRemovedResult>> RemoveAsync(
        string? expectedRevision,
        CancellationToken cancellationToken)
    {
        this.RemovedRevision = expectedRevision;
        return Task.FromResult(Result.Success(this.RemoveResult));
    }
}
