using ChangeLens.Core.Comparisons.Constants;
using ChangeLens.Core.Git.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Comparisons.Helpers;

/// <summary>
///     Provides the stable terminal errors shared by every local comparison Git command.
/// </summary>
internal static class ComparisonInspectionErrors
{
    /// <summary>
    ///     The failure returned when comparison inspection exceeds its time budget.
    /// </summary>
    internal static readonly OperationError TimedOut =
        OperationError.Timeout("Comparison inspection exceeded its allowed time.", ComparisonErrorCode.TimedOut);

    /// <summary>
    ///     The failure returned when comparison output exceeds the supported local inspection limit.
    /// </summary>
    internal static readonly OperationError TooLarge =
        OperationError.UnprocessableInput("The comparison exceeds the supported local inspection limit.", ComparisonErrorCode.TooLarge);

    /// <summary>
    ///     The failure returned whenever Git comparison output does not match the reviewed grammar.
    /// </summary>
    internal static readonly OperationError InspectionFailed =
        OperationError.ExternalDependencyFailure("Git comparison inspection failed.", ComparisonErrorCode.InspectionFailed);

    /// <summary>
    ///     Creates the immutable terminal-error policy for one comparison command.
    /// </summary>
    /// <returns>The comparison timeout, output-limit, and inspection errors.</returns>
    internal static GitCommandErrorPolicy Policy() => new(TimedOut, TooLarge, InspectionFailed);
}
