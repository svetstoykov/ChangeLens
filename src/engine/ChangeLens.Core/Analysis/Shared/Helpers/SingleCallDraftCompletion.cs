using ChangeLens.Core.Analysis.Shared.Models;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Core.Results.Models;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Core.Analysis.Shared.Helpers;

/// <summary>
///     Runs the single model call shared by the curator and reviewer stages and parses its draft.
/// </summary>
internal static class SingleCallDraftCompletion
{
    /// <summary>
    ///     Requests one JSON completion, parses its draft within the output-character limit, and logs the outcome.
    /// </summary>
    /// <remarks>
    ///     A completion longer than <paramref name="maximumOutputCharacters" /> is not parsed and yields the empty draft.
    ///     When parsing fails and the provider stopped at the output-token limit, the failure reason says so.
    /// </remarks>
    /// <typeparam name="TDraft">The parsed draft type.</typeparam>
    /// <param name="completionClient">The provider-neutral completion client. Cannot be <see langword="null" />.</param>
    /// <param name="request">The completion request. Cannot be <see langword="null" />.</param>
    /// <param name="maximumOutputCharacters">The largest completion length that is parsed.</param>
    /// <param name="parser">The strict draft parser. Cannot be <see langword="null" />.</param>
    /// <param name="emptyDraft">Creates the draft used when the completion is not parsed. Cannot be <see langword="null" />.</param>
    /// <param name="stage">The stage name used in log messages and the default failure reason. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The stage logger. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A token that cancels the completion.</param>
    /// <returns>The completion and parsed draft, or the completion client's failure.</returns>
    /// <exception cref="ArgumentNullException">A reference argument is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">The completion client returned a success without a completion.</exception>
    internal static async Task<Result<SingleCallDraft<TDraft>>> CompleteAsync<TDraft>(
        IModelCompletionClient completionClient, ModelCompletionRequest request, int maximumOutputCharacters, DraftJsonParser<TDraft> parser,
        Func<TDraft> emptyDraft, string stage, ILogger logger, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(completionClient);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(emptyDraft);
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(logger);

        var completionResult = await completionClient.CompleteJsonAsync(request, cancellationToken);
        if (completionResult.IsFailure)
        {
            return Result.ErrorFromResult<SingleCallDraft<TDraft>>(completionResult);
        }

        var completion = completionResult.Data
            ?? throw new InvalidOperationException("A successful model completion result must contain a completion.");
        var inputCharacters = checked(request.SystemMessage.Length + request.UserMessage.Length);
        var outputCharacters = completion.Text.Length;
        TDraft draft;
        string? parseFailureReason;
        if (outputCharacters > maximumOutputCharacters)
        {
            draft = emptyDraft();
            parseFailureReason = "The completion exceeds the configured output-character limit.";
        }
        else if (!parser(completion.Text, out draft, out parseFailureReason))
        {
            parseFailureReason ??= $"The completion could not be parsed as a {stage.ToLowerInvariant()} draft.";
        }

        if (parseFailureReason is not null && completion.StoppedAtOutputLimit)
        {
            parseFailureReason = $"The provider cut the completion off at the output-token limit. {parseFailureReason}";
        }

        logger.LogInformation(
            "{Stage} completion {Outcome} from model {Model} in {LatencyMilliseconds:0.000} ms with {InputCharacters} input characters, "
            + "{OutputCharacters} output characters, input tokens {InputTokens}, output tokens {OutputTokens}, cached input tokens "
            + "{CachedInputTokens}, and reasoning tokens {ReasoningTokens}.",
            stage, parseFailureReason is null ? "parsed" : "parseFailed", completion.Model, completion.LatencyMilliseconds, inputCharacters,
            outputCharacters, completion.InputTokens, completion.OutputTokens, completion.CachedInputTokens, completion.ReasoningTokens);
        if (parseFailureReason is not null)
        {
            logger.LogWarning(
                "{Stage} completion was recorded as a parse failure: {Reason}; output characters {OutputCharacters}.",
                stage, parseFailureReason, outputCharacters);
        }

        return Result.Success(new SingleCallDraft<TDraft>(completion, draft, inputCharacters, outputCharacters, parseFailureReason));
    }
}
