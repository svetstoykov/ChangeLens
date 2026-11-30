using ChangeLens.Core.Analysis.Publication.Models;
using ChangeLens.Core.Analysis.Review.Models;
using ChangeLens.Core.Analysis.Shared.Models;

namespace ChangeLens.Engine.Analysis.Pipeline.Models;

/// <summary>
///     Represents what the reviewer adds to a run: the review result that publication carries and the removal records
///     finding validation produced.
/// </summary>
/// <param name="Review">The review result. Cannot be <see langword="null" />.</param>
/// <param name="Removals">The reviewer's removal records in draft order. Empty unless the review ran. Cannot be <see langword="null" />.</param>
internal sealed record ReviewContribution(PublicationReview Review, IReadOnlyList<ValidationRemoval> Removals)
{
    /// <summary>Gets the contribution of a review that was not run.</summary>
    internal static ReviewContribution NotRun { get; } = new(PublicationReview.NotRun, []);

    /// <summary>Creates the contribution of a review that failed.</summary>
    /// <param name="reason">The failure cause.</param>
    /// <returns>The contribution carrying the failure cause.</returns>
    internal static ReviewContribution Failed(ReviewFailureReason reason) => new(PublicationReview.Failed(reason), []);
}
