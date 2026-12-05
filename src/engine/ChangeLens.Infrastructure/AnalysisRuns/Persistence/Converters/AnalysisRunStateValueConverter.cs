using System.Collections.Frozen;
using ChangeLens.Core.AnalysisRuns.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ChangeLens.Infrastructure.AnalysisRuns.Persistence.Converters;

/// <summary>
///     Converts <see cref="AnalysisRunState" /> to and from the camelCase literal enforced by the
///     <c>CK_analysis_runs_state</c> check constraint.
/// </summary>
internal sealed class AnalysisRunStateValueConverter() : ValueConverter<AnalysisRunState, string>(
    state => ToLiteral(state),
    literal => FromLiteral(literal))
{
    private static readonly FrozenDictionary<AnalysisRunState, string> LiteralsByState =
        new Dictionary<AnalysisRunState, string>
        {
            [AnalysisRunState.PendingCapture] = "pendingCapture",
            [AnalysisRunState.Capturing] = "capturing",
            [AnalysisRunState.UnderstandingRepository] = "understandingRepository",
            [AnalysisRunState.CollectingEvidence] = "collectingEvidence",
            [AnalysisRunState.ConnectingEvidence] = "connectingEvidence",
            [AnalysisRunState.AssemblingStory] = "assemblingStory",
            [AnalysisRunState.ValidatingAndPublishing] = "validatingAndPublishing",
            [AnalysisRunState.Completed] = "completed",
            [AnalysisRunState.CompletedWithLimitations] = "completedWithLimitations",
            [AnalysisRunState.Cancelled] = "cancelled",
            [AnalysisRunState.Failed] = "failed",
            [AnalysisRunState.Interrupted] = "interrupted",
        }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, AnalysisRunState> StatesByLiteral =
        LiteralsByState.ToFrozenDictionary(pair => pair.Value, pair => pair.Key);

    private static readonly FrozenDictionary<string, AnalysisRunState> LegacyStatesByLiteral =
        new Dictionary<string, AnalysisRunState>
        {
            ["discovering"] = AnalysisRunState.CollectingEvidence,
            ["collecting"] = AnalysisRunState.AssemblingStory,
            ["persisting"] = AnalysisRunState.ValidatingAndPublishing,
        }.ToFrozenDictionary();

    private static string ToLiteral(AnalysisRunState state) => LiteralsByState[state];

    private static AnalysisRunState FromLiteral(string literal) =>
        StatesByLiteral.TryGetValue(literal, out var state)
            ? state
            : LegacyStatesByLiteral.TryGetValue(literal, out var legacyState)
                ? legacyState
                : throw new ArgumentOutOfRangeException(nameof(literal), literal, "The stored analysis run state is not recognized.");
}
