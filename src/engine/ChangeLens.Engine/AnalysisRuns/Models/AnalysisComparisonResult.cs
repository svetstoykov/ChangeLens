using System.Text.Json.Serialization;

namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the immutable accepted comparison identity in an analysis summary.
/// </summary>
/// <param name="Target">The exact comparison target reference.</param>
/// <param name="TargetRevision">The revision resolved for the comparison target.</param>
/// <param name="FreshnessToken">The lowercase SHA-256 token for the accepted comparison.</param>
/// <param name="Source">
///     The exact analyzed source reference, or <see langword="null" /> when the run analyzed the checked-out HEAD.
/// </param>
internal sealed record AnalysisComparisonResult(
    string Target,
    string TargetRevision,
    string FreshnessToken,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Source);
