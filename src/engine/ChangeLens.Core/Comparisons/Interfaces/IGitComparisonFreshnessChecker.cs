using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Comparisons.Interfaces;

/// <summary>
///     Defines freshness checks for prepared local Git comparisons.
/// </summary>
/// <remarks>
///     Implementations are registered as scoped services. They serve one request and do not need to be thread-safe.
/// </remarks>
public interface IGitComparisonFreshnessChecker
{
    /// <summary>
    ///     Asynchronously checks whether a prepared comparison freshness token remains current.
    /// </summary>
    /// <param name="path">The selected repository directory path.</param>
    /// <param name="target">The exact full local or cached remote-tracking reference.</param>
    /// <param name="source">
    ///     The exact full local or cached remote-tracking source reference, or <see langword="null" /> to check the
    ///     checked-out HEAD.
    /// </param>
    /// <param name="freshnessToken">The lowercase SHA-256 token from comparison preparation.</param>
    /// <param name="cancellationToken">
    ///     A <see cref="CancellationToken" /> to observe while waiting for the task to complete.
    /// </param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the resolved freshness check.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    ///     The <paramref name="cancellationToken" /> is canceled.
    /// </exception>
    Task<Result<ComparisonFreshnessCheck>> CheckAsync(
        string? path,
        string? target,
        string? source,
        string? freshnessToken,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Asynchronously computes the current freshness token for a prepared comparison.
    /// </summary>
    /// <param name="path">The selected repository directory path.</param>
    /// <param name="target">The exact full local or cached remote-tracking reference.</param>
    /// <param name="source">
    ///     The exact full local or cached remote-tracking source reference, or <see langword="null" /> to compute the
    ///     checked-out HEAD token.
    /// </param>
    /// <param name="cancellationToken">
    ///     A <see cref="CancellationToken" /> to observe while waiting for the task to complete.
    /// </param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the current freshness token, or a
    ///     failure when the repository, target, or source facts cannot be resolved.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    ///     The <paramref name="cancellationToken" /> is canceled.
    /// </exception>
    Task<Result<string>> GetCurrentTokenAsync(
        string? path,
        string? target,
        string? source,
        CancellationToken cancellationToken);
}
