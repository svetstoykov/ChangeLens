using ChangeLens.Core.Analysis.Correspondence.Helpers;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.Correspondence;

/// <summary>
///     Verifies how <see cref="CorrespondenceLanguageRules" /> reads the file name from a Git path.
/// </summary>
public sealed class CorrespondenceLanguageRulesTests
{
    /// <summary>
    ///     Treats only a forward slash as a directory separator, so a backslash stays part of the file name.
    /// </summary>
    /// <param name="path">The repository-relative path Git reports.</param>
    /// <param name="expected">The expected language, or <see langword="null" /> when the path is not recognized.</param>
    [Theory]
    [InlineData("src/CMakeLists.txt", "cmake")]
    [InlineData("src/notes\\CMakeLists.txt", "text")]
    [InlineData("src/Makefile", "make")]
    [InlineData("src/notes\\Makefile", null)]
    public void LanguageFor_SplitsTheFileNameOnForwardSlashOnly(string path, string? expected)
    {
        Assert.Equal(expected, CorrespondenceLanguageRules.LanguageFor(path));
    }
}
