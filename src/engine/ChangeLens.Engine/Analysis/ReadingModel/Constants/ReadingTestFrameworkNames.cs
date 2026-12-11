using ChangeLens.Core.Analysis.Symbols.Models;

namespace ChangeLens.Engine.Analysis.ReadingModel.Constants;

/// <summary>Provides the display names published for recognized test frameworks.</summary>
internal static class ReadingTestFrameworkNames
{
    /// <summary>Returns the protocol display name for a recognized test framework.</summary>
    /// <param name="framework">The recognized test framework, or <see langword="null" />.</param>
    /// <returns>The protocol display name, or <see langword="null" />.</returns>
    internal static string? For(TestFramework? framework)
    {
        if (framework is null)
        {
            return null;
        }

#pragma warning disable CS8524
        // The switch covers every named framework; only unnamed numeric enum values are suppressed.
        return framework.Value switch
        {
            TestFramework.Xunit => "xUnit",
            TestFramework.Nunit => "NUnit",
            TestFramework.Mstest => "MSTest",
            TestFramework.Vitest => "Vitest",
            TestFramework.Jest => "Jest",
            TestFramework.Playwright => "Playwright",
            TestFramework.Mocha => "Mocha",
            TestFramework.Pytest => "pytest",
            TestFramework.Unittest => "unittest",
            TestFramework.GoTest => "go test",
            TestFramework.RustTest => "built-in",
            TestFramework.Junit => "JUnit",
            TestFramework.Testng => "TestNG",
            TestFramework.Kotest => "Kotest",
            TestFramework.GoogleTest => "GoogleTest",
            TestFramework.Catch2 => "Catch2",
            TestFramework.Unity => "Unity",
            TestFramework.Check => "Check",
            TestFramework.Phpunit => "PHPUnit",
            TestFramework.Pest => "Pest",
            TestFramework.Rspec => "RSpec",
            TestFramework.Minitest => "Minitest",
            TestFramework.Scalatest => "ScalaTest",
            TestFramework.Munit => "MUnit",
            TestFramework.Bats => "Bats",
            TestFramework.Pester => "Pester",
            TestFramework.Expecto => "Expecto",
        };
#pragma warning restore CS8524
    }
}
