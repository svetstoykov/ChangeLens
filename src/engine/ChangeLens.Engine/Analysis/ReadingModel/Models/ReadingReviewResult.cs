namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of the review outcome.
/// </summary>
/// <param name="Status">The review status wire value.</param>
/// <param name="Recommendation">The recommendation wire value, or <see langword="null" /> unless the review ran.</param>
/// <param name="WithheldCount">The number of findings validation removed.</param>
/// <param name="FailureReason">The failure reason wire value, or <see langword="null" /> unless the review failed.</param>
internal sealed record ReadingReviewResult(string Status, string? Recommendation, int WithheldCount, string? FailureReason);
