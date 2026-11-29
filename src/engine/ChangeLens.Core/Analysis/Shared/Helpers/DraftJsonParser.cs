namespace ChangeLens.Core.Analysis.Shared.Helpers;

/// <summary>
///     Attempts to parse a complete model draft from its raw JSON completion.
/// </summary>
/// <typeparam name="TDraft">The parsed draft type.</typeparam>
/// <param name="json">The raw JSON completion.</param>
/// <param name="draft">The parsed draft, or an empty draft when parsing fails.</param>
/// <param name="failureReason">The parse failure reason, or <see langword="null" /> on success.</param>
/// <returns><see langword="true" /> when the complete draft satisfies the JSON shape.</returns>
internal delegate bool DraftJsonParser<TDraft>(string json, out TDraft draft, out string? failureReason);
