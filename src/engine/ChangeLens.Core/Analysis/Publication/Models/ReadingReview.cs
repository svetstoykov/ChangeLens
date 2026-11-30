using ChangeLens.Core.Analysis.Review.Models;

namespace ChangeLens.Core.Analysis.Publication.Models;

/// <summary>Represents the published outcome of the review.</summary>
/// <param name="Status">The review status.</param>
/// <param name="Recommendation">The derived recommendation, or <see langword="null" /> unless the review ran.</param>
/// <param name="WithheldCount">The number of findings validation removed. It is zero unless the review ran.</param>
/// <param name="FailureReason">The failure cause, or <see langword="null" /> unless the review failed.</param>
public sealed record ReadingReview(
    ReadingReviewStatus Status, ReadingReviewRecommendation? Recommendation, int WithheldCount, ReviewFailureReason? FailureReason = null);
