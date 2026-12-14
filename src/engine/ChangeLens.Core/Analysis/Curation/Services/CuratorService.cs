using ChangeLens.Core.Analysis.Curation.Helpers;
using ChangeLens.Core.Analysis.Curation.Interfaces;
using ChangeLens.Core.Analysis.Curation.Models;
using ChangeLens.Core.Analysis.EvidenceBinder.Helpers;
using ChangeLens.Core.Analysis.Shared.Helpers;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;
using EvidenceBinderModel = ChangeLens.Core.Analysis.EvidenceBinder.Models.EvidenceBinder;

namespace ChangeLens.Core.Analysis.Curation.Services;

/// <summary>
///     Calls the completion port once and parses the returned curator draft.
/// </summary>
public sealed class CuratorService : ICuratorService
{
    private readonly IModelCompletionClient _completionClient;
    private readonly CuratorOptions _options;
    private readonly ILogger<CuratorService> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CuratorService" /> class.
    /// </summary>
    /// <param name="completionClient">The provider-neutral completion client. Cannot be <see langword="null" />.</param>
    /// <param name="options">The curator call limits. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The logger for completion outcomes. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException">A reference argument is <see langword="null" />.</exception>
    public CuratorService(
        IModelCompletionClient completionClient,
        CuratorOptions options,
        ILogger<CuratorService> logger)
    {
        ArgumentNullException.ThrowIfNull(completionClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        this._completionClient = completionClient;
        this._options = options;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<CuratorOutcome>> CurateAsync(EvidenceBinderModel binder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(binder);
        cancellationToken.ThrowIfCancellationRequested();

        var systemMessage = CuratorSystemMessage.Render(binder);
        var userMessage = EvidenceBinderJson.SerializePayload(binder);
        var request = new ModelCompletionRequest(
            systemMessage, userMessage, this._options.MaximumOutputTokens, this._options.ReasoningEffort,
            ResponseKind: ModelCompletionResponseKind.Curation);
        var callResult = await SingleCallDraftCompletion.CompleteAsync<MentalModelDraft>(
            this._completionClient, request, this._options.MaximumOutputCharacters, CuratorDraftJson.TryParse, CuratorDraftJson.EmptyDraft,
            "Curator", this._logger, cancellationToken);
        if (callResult.IsFailure)
        {
            return Result.ErrorFromResult<CuratorOutcome>(callResult);
        }

        var call = callResult.Data ?? throw new InvalidOperationException("A successful curator call result must contain its draft.");
        var completion = call.Completion;
        var diagnostics = new CuratorDiagnostics(
            completion.Model, completion.LatencyMilliseconds, call.InputCharacters, call.OutputCharacters, completion.InputTokens,
            completion.OutputTokens, completion.CachedInputTokens, completion.ReasoningTokens, call.ParseFailureReason, call.Draft.DroppedNodeIds,
            completion.Text, systemMessage);
        return Result.Success(new CuratorOutcome(call.Draft, diagnostics));
    }
}
