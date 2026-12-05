using ChangeLens.Core.Analysis.RelatedTests.Helpers;
using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.Symbols.Models;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.RelatedTests;

/// <summary>
///     Verifies area attribution for statically linked test files.
/// </summary>
public sealed class RelatedTestAreaAttributorTests
{
    /// <summary>
    ///     Attributes tests to every overlapping area and keeps tests with no overlapping area.
    /// </summary>
    [Fact]
    public void Attribute_MapsOverlappingAreasAndKeepsUnexplainedLinks()
    {
        var tests = new[]
        {
            Test("tests/A_test.py", ["src/A.cs", "src/B.cs"]),
            Test("tests/B_test.py", ["src/C.cs"]),
            Test("tests/Z_test.py", ["src/Z.cs"]),
        };
        var areas = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["area-2"] = ["src/B.cs", "src/C.cs"],
            ["area-1"] = ["src/A.cs"],
            ["area-3"] = ["src/D.cs"],
        };

        var assignments = RelatedTestAreaAttributor.Attribute(areas, tests);

        Assert.Equal(["tests/A_test.py", "tests/B_test.py", "tests/Z_test.py"], assignments.Select(assignment => assignment.Path));
        Assert.Equal(["area-1", "area-2"], assignments[0].AreaIds);
        Assert.Equal(["area-2"], assignments[1].AreaIds);
        Assert.Empty(assignments[2].AreaIds);
    }

    private static RelatedTestFile Test(string path, IReadOnlyList<string> linkedPaths) => new(
        path,
        new string('a', 40),
        "python",
        TestFramework.Pytest,
        [RelatedTestLinkKind.SymbolReference],
        linkedPaths,
        ["PaymentClient"],
        [new RelatedTestCase("test_it", 3)]);
}
