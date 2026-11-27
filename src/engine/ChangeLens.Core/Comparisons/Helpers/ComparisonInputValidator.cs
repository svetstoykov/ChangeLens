using System.Security.Cryptography;
using System.Text;
using ChangeLens.Core.Comparisons.Constants;
using ChangeLens.Core.Git.Helpers;

namespace ChangeLens.Core.Comparisons.Helpers;

/// <summary>
///     Validates comparison targets and freshness tokens supplied across the engine boundary before repository I/O.
/// </summary>
internal static class ComparisonInputValidator
{
    private const string LocalBranchPrefix = "refs/heads/";
    private const string RemoteTrackingPrefix = "refs/remotes/";

    /// <summary>
    ///     Validates the target namespace, ref shape, and Unicode bound of an exact comparison target.
    /// </summary>
    /// <remarks>
    ///     A target is a nonblank local branch under <c>refs/heads/</c> or a remote-tracking branch
    ///     <c>refs/remotes/&lt;remote&gt;/&lt;branch&gt;</c> with at most <see cref="ComparisonLimits.MaximumRefScalars" />
    ///     Unicode scalars and a shape accepted by <see cref="GitReferenceName.HasValidShape" />.
    /// </remarks>
    /// <param name="target">The supplied exact target.</param>
    /// <returns><see langword="true" /> when the target can proceed to exact discovery and Git validation.</returns>
    internal static bool IsApprovedTargetShape(string? target)
    {
        if (string.IsNullOrWhiteSpace(target)
            || !UnicodeScalars.HasAtMost(target, ComparisonLimits.MaximumRefScalars)
            || !GitReferenceName.HasValidShape(target))
        {
            return false;
        }

        if (target.StartsWith(LocalBranchPrefix, StringComparison.Ordinal))
        {
            return target.Length > LocalBranchPrefix.Length;
        }

        return IsRemoteTrackingName(target);
    }

    /// <summary>
    ///     Determines whether a well-formed reference name is a remote-tracking branch with a remote and a branch component.
    /// </summary>
    /// <param name="target">The reference name. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> for <c>refs/remotes/&lt;remote&gt;/&lt;branch&gt;</c>.</returns>
    internal static bool IsRemoteTrackingName(string target)
    {
        if (!target.StartsWith(RemoteTrackingPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var suffix = target[RemoteTrackingPrefix.Length..];
        return suffix.Contains('/') && !suffix.StartsWith('/') && !suffix.EndsWith('/');
    }

    /// <summary>
    ///     Determines whether a value is a target-list cursor: a well-formed local or remote-tracking reference name.
    /// </summary>
    /// <param name="value">The supplied cursor. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the cursor has the approved shape.</returns>
    internal static bool IsValidCursor(string value) =>
        UnicodeScalars.HasAtMost(value, ComparisonLimits.MaximumRefScalars)
        && (value.StartsWith(LocalBranchPrefix, StringComparison.Ordinal) || value.StartsWith(RemoteTrackingPrefix, StringComparison.Ordinal))
        && GitReferenceName.HasValidShape(value);

    /// <summary>
    ///     Validates a lowercase hexadecimal SHA-256 token.
    /// </summary>
    /// <param name="token">The supplied token.</param>
    /// <returns><see langword="true" /> when the token has the exact approved shape.</returns>
    internal static bool IsValidToken(string? token) =>
        token is not null
        && token.Length == ComparisonLimits.FingerprintHexLength
        && token.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    /// <summary>
    ///     Compares two approved tokens without an early exit.
    /// </summary>
    /// <param name="supplied">The caller-supplied token. Cannot be <see langword="null" />.</param>
    /// <param name="current">The freshly computed token. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when both tokens are identical.</returns>
    internal static bool TokensEqual(string supplied, string current) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(supplied), Encoding.ASCII.GetBytes(current));
}
