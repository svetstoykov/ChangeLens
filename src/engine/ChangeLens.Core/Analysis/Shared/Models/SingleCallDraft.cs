using ModelCompletionModel = ChangeLens.Core.ModelCompletion.Models.ModelCompletion;

namespace ChangeLens.Core.Analysis.Shared.Models;

/// <summary>
///     Represents one single-call model completion and the draft parsed from it.
/// </summary>
/// <typeparam name="TDraft">The parsed draft type.</typeparam>
/// <param name="Completion">The successful provider completion.</param>
/// <param name="Draft">The parsed draft, or the empty draft when parsing failed.</param>
/// <param name="InputCharacters">The combined system and user message length.</param>
/// <param name="OutputCharacters">The completion text length.</param>
/// <param name="ParseFailureReason">The parse failure reason, or <see langword="null" /> when the draft parsed.</param>
internal sealed record SingleCallDraft<TDraft>(
    ModelCompletionModel Completion, TDraft Draft, int InputCharacters, int OutputCharacters, string? ParseFailureReason);
