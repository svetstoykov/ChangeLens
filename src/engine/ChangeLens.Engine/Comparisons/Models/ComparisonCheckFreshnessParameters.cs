using System.Text.Json.Serialization;

namespace ChangeLens.Engine.Comparisons.Models;

/// <summary>
///     Represents the parameters for checking prepared comparison freshness.
/// </summary>
internal sealed class ComparisonCheckFreshnessParameters
{
    /// <summary>
    ///     Gets the selected repository directory path.
    /// </summary>
    [JsonRequired]
    public string Path { get; init; } = null!;

    /// <summary>
    ///     Gets the exact full local or cached remote-tracking reference.
    /// </summary>
    [JsonRequired]
    public string Target { get; init; } = null!;

    /// <summary>
    ///     Gets the exact analyzed source reference, when one was supplied.
    /// </summary>
    public string? Source { get; init; }

    /// <summary>
    ///     Gets the lowercase SHA-256 freshness token from comparison preparation.
    /// </summary>
    [JsonRequired]
    public string FreshnessToken { get; init; } = null!;
}
