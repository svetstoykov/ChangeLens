using System.Text.Json.Serialization;

namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the parameters for reading one side of one file from an analysis run.
/// </summary>
internal sealed class AnalysisGetFileContentParameters
{
    /// <summary>Gets the run identifier supplied by the caller.</summary>
    /// <value>The run identifier. It must be a valid GUID string.</value>
    [JsonRequired]
    public string RunId { get; init; } = null!;

    /// <summary>Gets the repository-relative path to read.</summary>
    [JsonRequired]
    public string Path { get; init; } = null!;

    /// <summary>Gets the side to read.</summary>
    /// <value>The side wire value, <c>before</c> or <c>after</c>.</value>
    [JsonRequired]
    public string Side { get; init; } = null!;
}
