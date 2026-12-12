using ChangeLens.Core.Comparisons.Models;

namespace ChangeLens.Core.Comparisons.Helpers;

/// <summary>
///     Creates the comparison descriptor for an approved source reference.
/// </summary>
internal static class ComparisonSourceDescriptorFactory
{
    /// <summary>
    ///     Creates a source descriptor from an approved full reference name and its resolved revision.
    /// </summary>
    /// <param name="fullName">The approved local or remote-tracking reference name. Cannot be <see langword="null" />.</param>
    /// <param name="revision">The resolved full object identifier. Cannot be <see langword="null" />.</param>
    /// <returns>The source descriptor with its supported kind, display name, full name, and revision.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="fullName" /> or <paramref name="revision" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="fullName" /> is not a local or remote-tracking reference name.
    /// </exception>
    internal static ComparisonTargetDescriptor Create(string fullName, string revision)
    {
        ArgumentNullException.ThrowIfNull(fullName);
        ArgumentNullException.ThrowIfNull(revision);

        if (fullName.StartsWith("refs/heads/", StringComparison.Ordinal))
        {
            return new ComparisonTargetDescriptor(ComparisonTargetKind.Local, fullName["refs/heads/".Length..], fullName, revision);
        }

        if (fullName.StartsWith("refs/remotes/", StringComparison.Ordinal))
        {
            return new ComparisonTargetDescriptor(
                ComparisonTargetKind.RemoteTracking, fullName["refs/remotes/".Length..], fullName, revision);
        }

        throw new ArgumentException("The source ref is not an approved local or remote-tracking reference.", nameof(fullName));
    }
}
