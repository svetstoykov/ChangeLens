using ChangeLens.Core.Git.Helpers;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Git;

/// <summary>
///     Verifies that <see cref="RepositoryRelativePath" /> treats both slash and backslash as separators.
/// </summary>
public sealed class RepositoryRelativePathTests
{
    /// <summary>
    ///     Finds the last separator regardless of which separator character it is.
    /// </summary>
    [Theory]
    [InlineData("src/app/Main.cs", 7)]
    [InlineData("src\\app\\Main.cs", 7)]
    [InlineData("src/app\\Main.cs", 7)]
    [InlineData("Main.cs", -1)]
    public void LastSeparatorIndexMatchesEitherSeparator(string path, int expected)
    {
        Assert.Equal(expected, RepositoryRelativePath.LastSeparatorIndex(path));
    }

    /// <summary>
    ///     Finds the first separator regardless of which separator character it is.
    /// </summary>
    [Theory]
    [InlineData("src/app/Main.cs", 3)]
    [InlineData("src\\app/Main.cs", 3)]
    [InlineData("Main.cs", -1)]
    public void FirstSeparatorIndexMatchesEitherSeparator(string path, int expected)
    {
        Assert.Equal(expected, RepositoryRelativePath.FirstSeparatorIndex(path));
    }

    /// <summary>
    ///     Splits on both separators and drops empty segments.
    /// </summary>
    [Fact]
    public void SegmentsSplitsOnEitherSeparatorAndDropsEmptySegments()
    {
        Assert.Equal(["src", "app", "Main.cs"], RepositoryRelativePath.Segments("src/app\\Main.cs"));
    }
}
