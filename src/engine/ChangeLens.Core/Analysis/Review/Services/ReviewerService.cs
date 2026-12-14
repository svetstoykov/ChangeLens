using ChangeLens.Core.Analysis.EvidenceBinder.Helpers;
using ChangeLens.Core.Analysis.Review.Helpers;
using ChangeLens.Core.Analysis.Review.Interfaces;
using ChangeLens.Core.Analysis.Review.Models;
using ChangeLens.Core.Analysis.Shared.Helpers;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;
using EvidenceBinderModel = ChangeLens.Core.Analysis.EvidenceBinder.Models.EvidenceBinder;

namespace ChangeLens.Core.Analysis.Review.Services;

/// <summary>
///     Calls the completion port once and parses the returned reviewer draft.
/// </summary>
public sealed class ReviewerService : IReviewerService
{
    private readonly IModelCompletionClient _completionClient;
    private readonly ReviewerOptions _options;
    private readonly ILogger<ReviewerService> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ReviewerService" /> class.
    /// </summary>
    /// <param name="completionClient">The provider-neutral completion client. Cannot be <see langword="null" />.</param>
    /// <param name="options">The reviewer call limits. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The logger for completion outcomes. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException">A reference argument is <see langword="null" />.</exception>
    public ReviewerService(IModelCompletionClient completionClient, ReviewerOptions options, ILogger<ReviewerService> logger)
    {
        ArgumentNullException.ThrowIfNull(completionClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        this._completionClient = completionClient;
        this._options = options;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<ReviewerOutcome>> ReviewAsync(EvidenceBinderModel binder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(binder);
        cancellationToken.ThrowIfCancellationRequested();

        var systemMessage = ReviewerSystemMessage.Render(binder.Contract);
        var userMessage = EvidenceBinderJson.SerializePayload(binder);
        var request = new ModelCompletionRequest(
            systemMessage, userMessage, this._options.MaximumOutputTokens, this._options.ReasoningEffort, this._options.Model,
            ModelCompletionResponseKind.Review);
        var callResult = await SingleCallDraftCompletion.CompleteAsync<ReviewerDraft>(
            this._completionClient, request, this._options.MaximumOutputCharacters, ReviewerDraftJson.TryParse, ReviewerDraftJson.EmptyDraft,
            "Reviewer", this._logger, cancellationToken);
        if (callResult.IsFailure)
        {
            return Result.ErrorFromResult<ReviewerOutcome>(callResult);
        }

        var call = callResult.Data ?? throw new InvalidOperationException("A successful reviewer call result must contain its draft.");
        var completion = call.Completion;
        var diagnostics = new ReviewerDiagnostics(
            completion.Model, completion.LatencyMilliseconds, call.InputCharacters, call.OutputCharacters, completion.InputTokens,
            completion.OutputTokens, completion.CachedInputTokens, completion.ReasoningTokens, call.ParseFailureReason,
            call.ParseFailureReason is null ? null
                : completion.StoppedAtOutputLimit ? ReviewFailureReason.OutputLimit : ReviewFailureReason.ParseFailure);
        return Result.Success(new ReviewerOutcome(call.Draft, diagnostics));
    }
}
