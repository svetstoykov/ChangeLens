using ChangeLens.Core.Analysis.Symbols.Models;

namespace ChangeLens.Core.Analysis.Symbols.Constants;

/// <summary>
///     Provides the stable identifiers published for test frameworks.
/// </summary>
public static class TestFrameworkIds
{
    /// <summary>
    ///     Returns the stable identifier for a test framework.
    /// </summary>
    /// <param name="framework">The test framework.</param>
    /// <returns>The stable identifier such as <c>xunit</c> or <c>goTest</c>.</returns>
    public static string For(TestFramework framework) => framework switch
    {
        TestFramework.Xunit => "xunit",
        TestFramework.Nunit => "nunit",
        TestFramework.Mstest => "mstest",
        TestFramework.Vitest => "vitest",
        TestFramework.Jest => "jest",
        TestFramework.Playwright => "playwright",
        TestFramework.Mocha => "mocha",
        TestFramework.Pytest => "pytest",
        TestFramework.Unittest => "unittest",
        TestFramework.GoTest => "goTest",
        TestFramework.RustTest => "rustTest",
        _ => throw new ArgumentOutOfRangeException(nameof(framework), framework, "The test framework is not recognized."),
    };
}
