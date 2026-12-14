using System.Diagnostics;
using System.Text.Json;
using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.AnalysisRuns.Interfaces;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Helpers;
using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Engine.ProviderSettings.Constants;
using ChangeLens.Engine.ProviderSettings.Helpers;
using ChangeLens.Engine.ProviderSettings.Interfaces;
using ChangeLens.Engine.ProviderSettings.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Engine.ProviderSettings.Services;

/// <summary>
///     Reads, validates, probes, saves, and removes the single saved provider profile.
/// </summary>
/// <remarks>
///     The Engine registers this service as scoped. It performs every busy and revision check inside the calling
///     handler and never returns or logs the stored API key.
/// </remarks>
/// <param name="profileStore">The scoped provider profile store.</param>
/// <param name="catalogSource">The bundled model catalog source.</param>
/// <param name="modelQueryService">The bundled model query service.</param>
/// <param name="analysisRunStore">The durable analysis-run store used for the busy check.</param>
/// <param name="binderOptions">The configured evidence-binder budget.</param>
/// <param name="serviceScopeFactory">The factory that creates the isolated connection-test scope.</param>
/// <param name="logger">The provider settings operation logger.</param>
internal sealed class ProviderSettingsService(
    IProviderProfileStore profileStore,
    IProviderModelCatalogSource catalogSource,
    IProviderModelQueryService modelQueryService,
    IAnalysisRunStore analysisRunStore,
    EvidenceBinderOptions binderOptions,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<ProviderSettingsService> logger) : IProviderSettingsService
{
    /// <inheritdoc />
    public async Task<Result<ProviderSettingsGetResult>> GetAsync(CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var stateResult = await profileStore.ReadStateAsync(cancellationToken);
        if (stateResult.IsFailure)
        {
            this.LogOutcome("Get", "storageFailed", startedAt, LogLevel.Warning);
            return Result.ErrorFromResult<ProviderSettingsGetResult>(stateResult);
        }

        var state = stateResult.Data!;
        switch (state.Kind)
        {
            case ProviderProfileStateKind.Absent:
                this.LogOutcome("Get", "absent", startedAt);
                return new ProviderSettingsGetResult(ProviderSettingsProtocolConstants.AbsentState, null, null);
            case ProviderProfileStateKind.Unreadable:
                this.LogOutcome("Get", "unreadable", startedAt, LogLevel.Warning);
                return new ProviderSettingsGetResult(
                    ProviderSettingsProtocolConstants.UnreadableState, null, state.RecoveryRevision);
            default:
                var summaryResult = ProviderSettingsSummaryMapper.Map(state.Profile!);
                if (summaryResult.IsFailure)
                {
                    this.LogOutcome("Get", "invalidProfile", startedAt, LogLevel.Warning);
                    return Result.ErrorFromResult<ProviderSettingsGetResult>(summaryResult);
                }

                this.LogOutcome("Get", "configured", startedAt);
                return new ProviderSettingsGetResult(
                    ProviderSettingsProtocolConstants.ConfiguredState, summaryResult.Data, null);
        }
    }

    /// <inheritdoc />
    public Result<ProviderSettingsModelsResult> ListModels(string? provider)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var result = modelQueryService.List(provider!);
        if (result.IsFailure)
        {
            this.LogOutcome("ListModels", "failed", startedAt, LogLevel.Warning);
            return Result.ErrorFromResult<ProviderSettingsModelsResult>(result);
        }

        var models = result.Data!.Models
            .Select(model => new ProviderSettingsModelOption(
                model.Identifier,
                model.DisplayName,
                model.ContextWindowTokens,
                model.MaxOutputTokens,
                model.InputLimitTokens))
            .ToArray();
        this.LogOutcome("ListModels", "found", startedAt);
        return new ProviderSettingsModelsResult(models, result.Data.AllowsManualEntry);
    }

    /// <inheritdoc />
    public async Task<Result<ProviderSettingsSavedResult>> TestAndSaveAsync(
        ProviderSettingsTestAndSaveParameters parameters,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var startedAt = Stopwatch.GetTimestamp();
        var busyResult = await analysisRunStore.HasActiveOrPendingAsync(cancellationToken);
        if (busyResult.IsFailure)
        {
            this.LogOutcome("TestAndSave", "storageFailed", startedAt, LogLevel.Warning);
            return StorageFailed<ProviderSettingsSavedResult>();
        }

        if (busyResult.Data)
        {
            this.LogOutcome("TestAndSave", "busy", startedAt, LogLevel.Warning);
            return BusySaved();
        }

        var stateResult = await profileStore.ReadStateAsync(cancellationToken);
        if (stateResult.IsFailure)
        {
            this.LogOutcome("TestAndSave", "storageFailed", startedAt, LogLevel.Warning);
            return Result.ErrorFromResult<ProviderSettingsSavedResult>(stateResult);
        }

        var state = stateResult.Data!;
        var currentRevision = CurrentRevision(state);
        if (!string.Equals(currentRevision, parameters.ExpectedRevision, StringComparison.Ordinal))
        {
            this.LogOutcome("TestAndSave", "staleRevision", startedAt, LogLevel.Warning);
            return StaleSaved();
        }

        if (!IsValidProposedRevision(parameters.ProposedRevision))
        {
            this.LogOutcome("TestAndSave", "invalidProfile", startedAt, LogLevel.Warning);
            return InvalidProfile("revision", "must be 16 to 64 characters of letters, digits, or hyphens.");
        }

        var keyResult = ResolveApiKey(state, parameters);
        if (keyResult.IsFailure)
        {
            this.LogOutcome("TestAndSave", "invalidProfile", startedAt, LogLevel.Warning);
            return Result.ErrorFromResult<ProviderSettingsSavedResult>(keyResult);
        }

        var draft = new ProviderProfile(
            ProviderSettingsConstants.CurrentVersion,
            parameters.ProposedRevision,
            parameters.Provider,
            parameters.Connection,
            parameters.Model,
            parameters.ContextWindowTokens,
            parameters.MaxOutputTokens,
            parameters.InputLimitTokens,
            parameters.Port,
            keyResult.Data);
        var profileValidation = ProviderProfileValidator.Validate(draft);
        if (profileValidation.IsFailure)
        {
            this.LogOutcome("TestAndSave", "invalidProfile", startedAt, LogLevel.Warning);
            return InvalidProfileFrom(profileValidation);
        }

        var snapshotResult = catalogSource.Read();
        if (snapshotResult.IsFailure)
        {
            this.LogOutcome("TestAndSave", "catalogUnreadable", startedAt, LogLevel.Warning);
            return Result.ErrorFromResult<ProviderSettingsSavedResult>(snapshotResult);
        }

        var selection = new ProviderModelSelection(
            parameters.Provider,
            parameters.Model,
            parameters.ContextWindowTokens,
            parameters.MaxOutputTokens,
            parameters.InputLimitTokens);
        var modelValidation = ProviderModelValidator.Validate(selection, snapshotResult.Data!, binderOptions);
        if (modelValidation.IsFailure)
        {
            this.LogOutcome("TestAndSave", "invalidProfile", startedAt, LogLevel.Warning);
            return InvalidProfileFrom(modelValidation);
        }

        var probeResult = await this.ProbeAsync(draft, startedAt, cancellationToken);
        if (probeResult.IsFailure)
        {
            return Result.ErrorFromResult<ProviderSettingsSavedResult>(probeResult);
        }

        var summaryResult = ProviderSettingsSummaryMapper.Map(draft);
        if (summaryResult.IsFailure)
        {
            this.LogOutcome("TestAndSave", "invalidProfile", startedAt, LogLevel.Warning);
            return Result.ErrorFromResult<ProviderSettingsSavedResult>(summaryResult);
        }

        var writeResult = await profileStore.WriteAsync(draft, cancellationToken);
        if (writeResult.IsFailure)
        {
            this.LogOutcome("TestAndSave", "storageFailed", startedAt, LogLevel.Warning);
            return StorageFailed<ProviderSettingsSavedResult>();
        }

        this.LogOutcome("TestAndSave", "saved", startedAt);
        return new ProviderSettingsSavedResult(ProviderSettingsProtocolConstants.SavedState, summaryResult.Data!);
    }

    /// <inheritdoc />
    public async Task<Result<ProviderSettingsRemovedResult>> RemoveAsync(
        string? expectedRevision,
        CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var busyResult = await analysisRunStore.HasActiveOrPendingAsync(cancellationToken);
        if (busyResult.IsFailure)
        {
            this.LogOutcome("Remove", "storageFailed", startedAt, LogLevel.Warning);
            return StorageFailed<ProviderSettingsRemovedResult>();
        }

        if (busyResult.Data)
        {
            this.LogOutcome("Remove", "busy", startedAt, LogLevel.Warning);
            return BusyRemoved();
        }

        var stateResult = await profileStore.ReadStateAsync(cancellationToken);
        if (stateResult.IsFailure)
        {
            this.LogOutcome("Remove", "storageFailed", startedAt, LogLevel.Warning);
            return Result.ErrorFromResult<ProviderSettingsRemovedResult>(stateResult);
        }

        var currentRevision = CurrentRevision(stateResult.Data!);
        if (!string.Equals(currentRevision, expectedRevision, StringComparison.Ordinal))
        {
            this.LogOutcome("Remove", "staleRevision", startedAt, LogLevel.Warning);
            return StaleRemoved();
        }

        var removeResult = await profileStore.RemoveAsync(cancellationToken);
        if (removeResult.IsFailure)
        {
            this.LogOutcome("Remove", "storageFailed", startedAt, LogLevel.Warning);
            return StorageFailed<ProviderSettingsRemovedResult>();
        }

        this.LogOutcome("Remove", "removed", startedAt);
        return new ProviderSettingsRemovedResult(ProviderSettingsProtocolConstants.RemovedState);
    }

    private async Task<Result> ProbeAsync(ProviderProfile draft, long startedAt, CancellationToken cancellationToken)
    {
        await using var probeScope = serviceScopeFactory.CreateAsyncScope();
        var context = probeScope.ServiceProvider.GetRequiredService<IProviderProfileContext>();
        context.Set(draft);
        try
        {
            var client = probeScope.ServiceProvider.GetRequiredService<IModelCompletionClient>();
            var request = new ModelCompletionRequest(
                ProviderSettingsProtocolConstants.ProbeSystemMessage,
                ProviderSettingsProtocolConstants.ProbeUserMessage,
                Math.Min(ProviderSettingsProtocolConstants.ProbeMaximumOutputTokens, draft.MaxOutputTokens),
                ResponseKind: ModelCompletionResponseKind.Probe);
            using var timeout = new CancellationTokenSource(ProviderSettingsProtocolConstants.ProbeTimeout);
            using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken, timeout.Token);
            Result<ChangeLens.Core.ModelCompletion.Models.ModelCompletion> completionResult;
            try
            {
                completionResult = await client.CompleteJsonAsync(request, linkedCancellation.Token);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                this.LogOutcome("Probe", "timedOut", startedAt, LogLevel.Warning);
                return Result.Fail(
                    OperationError.Timeout(
                        "The provider did not answer before the connection-test deadline.",
                        ProviderSettingsErrorCode.TestTimedOut));
            }

            if (completionResult.IsFailure)
            {
                var mapped = ProviderSettingsProbeFailureMapper.Map(completionResult.Errors[0]);
                this.LogOutcome("Probe", mapped.Code!, startedAt, LogLevel.Warning);
                return Result.Fail(mapped);
            }

            var completion = completionResult.Data!;
            if (completion.StoppedAtOutputLimit || !IsProbeAcknowledgement(completion.Text))
            {
                this.LogOutcome("Probe", "invalidResponse", startedAt, LogLevel.Warning);
                return Result.Fail(
                    OperationError.ExternalDependencyFailure(
                        "The provider did not return the required connection-test reply.",
                        ProviderSettingsErrorCode.TestInvalidResponse));
            }

            this.LogOutcome("Probe", "success", startedAt);
            return Result.Success();
        }
        finally
        {
            context.Clear();
        }
    }

    private static Result<string?> ResolveApiKey(ProviderProfileState state, ProviderSettingsTestAndSaveParameters parameters)
    {
        if (string.Equals(parameters.Connection, ProviderSettingsConstants.LocalConnection, StringComparison.Ordinal))
        {
            return parameters.Key is null
                ? Result.Success<string?>(null)
                : InvalidApiKeyProfile("key", "must be absent for the local connection.");
        }

        if (!string.Equals(parameters.Connection, ProviderSettingsConstants.ApiKeyConnection, StringComparison.Ordinal))
        {
            return InvalidApiKeyProfile("connection", "must be apiKey or local.");
        }

        if (parameters.Key is null)
        {
            return InvalidApiKeyProfile("key", "is required for an API-key connection.");
        }

        if (string.Equals(parameters.Key.Mode, ProviderSettingsProtocolConstants.ReuseKeyMode, StringComparison.Ordinal))
        {
            return state is { Kind: ProviderProfileStateKind.Configured, Profile: not null }
                && string.Equals(state.Profile.Provider, parameters.Provider, StringComparison.Ordinal)
                && string.Equals(state.Profile.Connection, parameters.Connection, StringComparison.Ordinal)
                && state.Profile.ApiKey is not null
                ? Result.Success<string?>(state.Profile.ApiKey)
                : InvalidApiKeyProfile("key", "can be reused only for the same saved provider and connection.");
        }

        if (string.Equals(parameters.Key.Mode, ProviderSettingsProtocolConstants.ReplaceKeyMode, StringComparison.Ordinal))
        {
            return string.IsNullOrEmpty(parameters.Key.ApiKey)
                ? InvalidApiKeyProfile("apiKey", "is required when replacing the stored key.")
                : Result.Success<string?>(parameters.Key.ApiKey);
        }

        return InvalidApiKeyProfile("key.mode", "must be reuse or replace.");
    }

    private static string? CurrentRevision(ProviderProfileState state) => state.Kind switch
    {
        ProviderProfileStateKind.Configured => state.Profile!.Revision,
        ProviderProfileStateKind.Unreadable => state.RecoveryRevision,
        _ => null,
    };

    private static bool IsValidProposedRevision(string? revision) =>
        revision is { Length: >= ProviderSettingsConstants.MinimumRevisionLength and <= ProviderSettingsConstants.MaximumRevisionLength }
        && revision.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');

    private static bool IsProbeAcknowledgement(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.EnumerateObject().Count() == 1
                && root.TryGetProperty("ok", out var acknowledgement)
                && acknowledgement.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static Result<ProviderSettingsSavedResult> InvalidProfileFrom(Result validation) =>
        Result.Fail<ProviderSettingsSavedResult>(
            OperationError.Validation(validation.Errors[0].Message, ProviderSettingsErrorCode.InvalidProfile));

    private static Result<ProviderSettingsSavedResult> InvalidProfile(string field, string requirement) =>
        Result.Fail<ProviderSettingsSavedResult>(
            OperationError.Validation(
                $"The provider settings field '{field}' {requirement}",
                ProviderSettingsErrorCode.InvalidProfile));

    private static Result<string?> InvalidApiKeyProfile(string field, string requirement) =>
        Result.Fail<string?>(
            OperationError.Validation(
                $"The provider settings field '{field}' {requirement}",
                ProviderSettingsErrorCode.InvalidProfile));

    private static Result<ProviderSettingsSavedResult> StaleSaved() =>
        Result.Fail<ProviderSettingsSavedResult>(
            OperationError.Conflict(
                "The provider settings changed since they were read.",
                ProviderSettingsErrorCode.StaleRevision));

    private static Result<ProviderSettingsSavedResult> BusySaved() =>
        Result.Fail<ProviderSettingsSavedResult>(
            OperationError.Conflict(
                "An analysis run is active or pending, so the provider settings cannot change.",
                ProviderSettingsErrorCode.Busy));

    private static Result<ProviderSettingsRemovedResult> BusyRemoved() =>
        Result.Fail<ProviderSettingsRemovedResult>(
            OperationError.Conflict(
                "An analysis run is active or pending, so the provider settings cannot change.",
                ProviderSettingsErrorCode.Busy));

    private static Result<ProviderSettingsRemovedResult> StaleRemoved() =>
        Result.Fail<ProviderSettingsRemovedResult>(
            OperationError.Conflict(
                "The provider settings changed since they were read.",
                ProviderSettingsErrorCode.StaleRevision));

    private static Result<T> StorageFailed<T>() =>
        OperationError.ExternalDependencyFailure(
            "The provider profile file could not be accessed.",
            ProviderSettingsErrorCode.StorageFailed);

    private void LogOutcome(string operation, string outcome, long startedAt, LogLevel level = LogLevel.Information) =>
        logger.Log(
            level,
            "{Operation} the provider settings with outcome {Outcome} in {ElapsedMilliseconds:0.000} ms.",
            operation,
            outcome,
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
}
