using System.Diagnostics;

namespace ChangeLens.Core.Git.Helpers;

/// <summary>
///     Calculates the time left in the shared budget of one Git-backed action.
/// </summary>
internal static class GitActionBudget
{
    /// <summary>
    ///     Calculates the time remaining in an action's shared budget.
    /// </summary>
    /// <param name="startedAt">The monotonic timestamp at which the action began.</param>
    /// <param name="totalBudget">The total time allowed for the action.</param>
    /// <returns>The remaining duration, which can be nonpositive.</returns>
    internal static TimeSpan Remaining(
        long startedAt,
        TimeSpan totalBudget) =>
        totalBudget - Stopwatch.GetElapsedTime(startedAt);
}
