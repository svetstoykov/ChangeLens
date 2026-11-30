using ChangeLens.Core.Analysis.FindingValidation.Models;
using ChangeLens.Core.Analysis.Review.Models;

namespace ChangeLens.Core.Analysis.Publication.Models;

/// <summary>Carries the review's result into publication: validated findings when it ran, or the reason it did not.</summary>
/// <param name="Status">The review status.</param>
/// <param name="Findings">The validated findings in reviewer draft order. Empty unless the review ran.</param>
/// <param name="WithheldCount">The number of findings validation removed. Zero unless the review ran.</param>
/// <param name="FailureReason">The failure cause, or <see langword="null" /> unless the review failed.</param>
public sealed record PublicationReview(
    ReadingReviewStatus Status, IReadOnlyList<ValidatedFinding> Findings, int WithheldCount, ReviewFailureReason? FailureReason = null)
{
    /// <summary>Gets the review result for a review that was not run.</summary>
    public static PublicationReview NotRun { get; } = new(ReadingReviewStatus.NotRun, [], 0);

    /// <summary>Gets the review result that drops the review's whole contribution because it did not fit.</summary>
    public static PublicationReview TooLarge { get; } = new(ReadingReviewStatus.TooLarge, [], 0);

    /// <summary>Creates the review result for a review that failed.</summary>
    /// <param name="reason">The failure cause.</param>
    /// <returns>The review result carrying the failure cause.</returns>
    public static PublicationReview Failed(ReviewFailureReason reason) => new(ReadingReviewStatus.Failed, [], 0, reason);

    /// <summary>Creates the result of a review that ran from its finding validation outcome.</summary>
    /// <param name="validation">The finding validation outcome.</param>
    /// <returns>The review result carrying the validated findings and the withheld count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validation" /> is <see langword="null" />.</exception>
    public static PublicationReview Ran(FindingValidationOutcome validation)
    {
        ArgumentNullException.ThrowIfNull(validation);
        return new PublicationReview(ReadingReviewStatus.Ran, validation.Findings, validation.WithheldCount);
    }
}
