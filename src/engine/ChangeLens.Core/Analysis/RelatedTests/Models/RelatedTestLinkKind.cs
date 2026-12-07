namespace ChangeLens.Core.Analysis.RelatedTests.Models;

/// <summary>
///     Defines the deterministic signals that link a test file to a changed source file.
/// </summary>
public enum RelatedTestLinkKind
{
    /// <summary>
    ///     The test file itself is part of the snapshot change.
    /// </summary>
    Changed,

    /// <summary>
    ///     The test file references a declared symbol in a changed file.
    /// </summary>
    SymbolReference,

    /// <summary>
    ///     The test file name stem matches a changed source file name stem.
    /// </summary>
    FilenameMatch,
}
