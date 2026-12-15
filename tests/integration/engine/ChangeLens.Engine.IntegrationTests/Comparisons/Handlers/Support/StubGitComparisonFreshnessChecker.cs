using ChangeLens.Core.Comparisons.Interfaces;
using ChangeLens.Core.Comparisons.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Engine.IntegrationTests.Comparisons.Handlers.Support;

/// <summary>
///     Provides one caller-selected comparison freshness check.
/// </summary>
/// <param name="check">The freshness check returned by every check.</param>
/// <param name="onCheck">An optional observer for the forwarded source reference.</param>
internal sealed class StubGitComparisonFreshnessChecker(
    ComparisonFreshnessCheck check,
    Action<string?>? onCheck = null,
    Func<string?, string?, string?, CancellationToken, Task<Result<string>>>? getCurrentToken = null) : IGitComparisonFreshnessChecker
{
    /// <inheritdoc />
    public Task<Result<ComparisonFreshnessCheck>> CheckAsync(
        string? path,
        string? target,
        string? source,
        string? freshnessToken,
        CancellationToken cancellationToken)
    {
        onCheck?.Invoke(source);
        return Task.FromResult(Result.Success(check));
    }

    /// <inheritdoc />
    public Task<Result<string>> GetCurrentTokenAsync(
        string? path,
        string? target,
        string? source,
        CancellationToken cancellationToken) =>
        getCurrentToken?.Invoke(path, target, source, cancellationToken)
        ?? Task.FromResult<Result<string>>(
            OperationError.NotFound("The comparison target is no longer available.", "comparison.targetUnavailable"));
}
