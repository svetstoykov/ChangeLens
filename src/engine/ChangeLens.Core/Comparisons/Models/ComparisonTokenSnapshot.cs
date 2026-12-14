namespace ChangeLens.Core.Comparisons.Models;

/// <summary>
///     Represents the current freshness token of a comparison together with the facts that resolved it.
/// </summary>
/// <param name="CurrentToken">
///     The current freshness token, or <see langword="null" /> when the target or source revision no longer exists.
/// </param>
/// <param name="Check">
///     The freshness check carrying the resolved repository and revisions when <paramref name="CurrentToken" /> is
///     present; otherwise the stale check.
/// </param>
internal sealed record ComparisonTokenSnapshot(string? CurrentToken, ComparisonFreshnessCheck Check);
