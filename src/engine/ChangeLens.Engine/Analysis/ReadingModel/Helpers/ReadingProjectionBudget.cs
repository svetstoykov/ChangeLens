using System.Text;
using ChangeLens.Core.AnalysisRuns.Constants;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Engine.Analysis.ReadingModel.Models;

namespace ChangeLens.Engine.Analysis.ReadingModel.Helpers;

/// <summary>
///     Decides whether a reading projection keeps the completed poll response inside the shell's response-line limit,
///     and trims structural evidence before any review fallback.
/// </summary>
internal static class ReadingProjectionBudget
{
    /// <summary>Determines whether the projection fits the completed poll response budget.</summary>
    /// <remarks>
    ///     The budget is the UTF-8 size of both documents plus <see cref="AnalysisRunLimits.PollSummaryMaxBytes" /> of
    ///     headroom for the rest of the summary, compared with <see cref="AnalysisRunLimits.MaximumPollResponseBytes" />.
    /// </remarks>
    /// <param name="projection">The projection to measure. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the completed poll carrying the projection stays within the limit.</returns>
    internal static bool Fits(AnalysisReadingProjection projection)
    {
        long bytes = Encoding.UTF8.GetByteCount(projection.ReadingModelJson);
        bytes += Encoding.UTF8.GetByteCount(projection.ValidationRemovalsJson);
        bytes += AnalysisRunLimits.PollSummaryMaxBytes;
        return bytes <= AnalysisRunLimits.MaximumPollResponseBytes;
    }

    /// <summary>Removes the published related-test files and marks the section truncated.</summary>
    /// <param name="structure">The structural section to trim. Cannot be <see langword="null" />.</param>
    /// <returns>The trimmed structural section.</returns>
    internal static ReadingStructureResult TrimRelatedTests(ReadingStructureResult structure) => structure with
    {
        RelatedTests = structure.RelatedTests with
        {
            Truncated = structure.RelatedTests.Truncated || structure.RelatedTests.Files.Count > 0,
            Files = [],
        },
    };

    /// <summary>Removes every published citation symbol.</summary>
    /// <param name="structure">The structural section to trim. Cannot be <see langword="null" />.</param>
    /// <returns>The trimmed structural section.</returns>
    internal static ReadingStructureResult TrimCitationSymbols(ReadingStructureResult structure) =>
        structure with { CitationSymbols = [] };
}
