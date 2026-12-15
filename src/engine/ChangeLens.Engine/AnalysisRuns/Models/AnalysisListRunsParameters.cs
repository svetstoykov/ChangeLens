using System.Text.Json.Serialization;

namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the parameters for listing the terminal analysis runs of a repository.
/// </summary>
internal sealed class AnalysisListRunsParameters
{
    /// <summary>Gets the selected repository directory path.</summary>
    /// <value>The repository directory path. It cannot be <see langword="null" />.</value>
    [JsonRequired]
    public string Path { get; init; } = null!;
}
