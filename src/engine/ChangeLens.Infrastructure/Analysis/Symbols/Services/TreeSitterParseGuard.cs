using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Services;

/// <summary>
///     Runs one synchronous parse on a background thread so a native parser cannot block the caller indefinitely.
/// </summary>
internal static class TreeSitterParseGuard
{
    /// <summary>
    ///     Runs a parse and returns a timeout or native-failure result when it does not finish in time.
    /// </summary>
    /// <typeparam name="T">The parse result type.</typeparam>
    /// <param name="parse">The synchronous parse operation. Cannot be <see langword="null" />.</param>
    /// <param name="timeout">The time allowed for the parse.</param>
    /// <returns>The parse result, or a file-level skip failure.</returns>
    internal static Result<T> Run<T>(Func<T> parse, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(parse);
        T? value = default;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                value = parse();
            }
            catch (Exception exception)
            {
                error = exception;
            }
        })
        {
            IsBackground = true,
            Name = "ChangeLens symbol parse",
        };
        thread.Start();
        var wait = timeout <= TimeSpan.Zero ? TimeSpan.Zero : timeout;
        if (!thread.Join(wait))
        {
            return Result.Fail<T>(OperationError.Timeout(
                "Source parsing exceeded its allowed time.", SymbolErrorCode.ParseTimedOut));
        }

        return error is null
            ? Result.Success(value!)
            : Result.Fail<T>(OperationError.ExternalDependencyFailure(
                "Source parsing failed.", SymbolErrorCode.ParseFailed));
    }
}
