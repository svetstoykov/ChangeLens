using ChangeLens.Core.Analysis.RelatedTests.Models;

namespace ChangeLens.Core.Analysis.RelatedTests.Helpers;

/// <summary>
///     Attributes linked test files to areas whose cited changed files overlap their linked paths.
/// </summary>
public static class RelatedTestAreaAttributor
{
    /// <summary>
    ///     Attributes every linked test file to each area that cites one of its linked changed paths.
    /// </summary>
    /// <param name="areaCitedPaths">The cited changed paths by area identifier. Cannot be <see langword="null" />.</param>
    /// <param name="tests">The linked test files in publication order. Cannot be <see langword="null" />.</param>
    /// <returns>One assignment per test file in input order, including tests with no attributed areas.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="areaCitedPaths" /> or <paramref name="tests" /> is <see langword="null" />.
    /// </exception>
    public static IReadOnlyList<RelatedTestAreaAssignment> Attribute(
        IReadOnlyDictionary<string, IReadOnlyList<string>> areaCitedPaths,
        IReadOnlyList<RelatedTestFile> tests)
    {
        ArgumentNullException.ThrowIfNull(areaCitedPaths);
        ArgumentNullException.ThrowIfNull(tests);
        var assignments = new List<RelatedTestAreaAssignment>(tests.Count);
        foreach (var test in tests)
        {
            var linkedPaths = test.LinkedChangedPaths.ToHashSet(StringComparer.Ordinal);
            var areaIds = areaCitedPaths
                .Where(area => area.Value.Any(linkedPaths.Contains))
                .Select(area => area.Key)
                .OrderBy(areaId => areaId, StringComparer.Ordinal)
                .ToArray();
            assignments.Add(new RelatedTestAreaAssignment(test.Path, areaIds));
        }

        return assignments;
    }
}
