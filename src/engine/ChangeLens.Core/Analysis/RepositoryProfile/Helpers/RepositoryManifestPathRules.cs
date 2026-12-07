using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Git.Helpers;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Provides the file-name patterns that classify repository manifests and container or CI markers.
/// </summary>
internal static class RepositoryManifestPathRules
{
    private static readonly HashSet<string> DotnetExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".csproj", ".sln", ".slnx",
    };

    /// <summary>
    ///     Returns the ecosystem key for a repository-relative manifest path, or <see langword="null" />.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns>One of <c>dotnet</c>, <c>node</c>, <c>python</c>, <c>go</c>, or <c>rust</c>, or <see langword="null" />.</returns>
    internal static string? EcosystemFor(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var fileName = FileName(path);
        if (DotnetExtensions.Contains(Path.GetExtension(fileName))
            || fileName.Equals(RepositoryProfileConstants.DotnetCentralPackagesFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.DotnetGlobalJsonFileName, StringComparison.OrdinalIgnoreCase))
        {
            return "dotnet";
        }

        if (fileName.Equals(RepositoryProfileConstants.NodePackageFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.NodeTypeScriptConfigFileName, StringComparison.OrdinalIgnoreCase))
        {
            return "node";
        }

        if (fileName.Equals(RepositoryProfileConstants.PythonProjectFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.PythonSetupConfigFileName, StringComparison.OrdinalIgnoreCase)
            || IsPythonRequirementsFile(fileName))
        {
            return "python";
        }

        if (fileName.Equals(RepositoryProfileConstants.GoModuleFileName, StringComparison.OrdinalIgnoreCase))
        {
            return "go";
        }

        return fileName.Equals(RepositoryProfileConstants.RustManifestFileName, StringComparison.OrdinalIgnoreCase) ? "rust" : null;
    }

    /// <summary>
    ///     Returns whether a repository-relative path is a container or CI marker definition.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the path declares a container or CI workflow.</returns>
    internal static bool IsMarker(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var fileName = FileName(path);
        if (fileName.Equals("Dockerfile", StringComparison.OrdinalIgnoreCase)
            || fileName.Equals("Containerfile", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (fileName.StartsWith("docker-compose", StringComparison.OrdinalIgnoreCase)
            && (fileName.EndsWith(".yml", StringComparison.OrdinalIgnoreCase) || fileName.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return path.StartsWith(".github/workflows/", StringComparison.Ordinal)
            && (fileName.EndsWith(".yml", StringComparison.OrdinalIgnoreCase) || fileName.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Returns the final segment of a repository-relative path.
    /// </summary>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <returns>The file name without a directory prefix.</returns>
    internal static string FileName(string path)
    {
        var separator = RepositoryRelativePath.LastSeparatorIndex(path);
        return separator < 0 ? path : path[(separator + 1)..];
    }

    /// <summary>
    ///     Returns whether a file name is a Python requirements manifest.
    /// </summary>
    /// <param name="fileName">The file name. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the name matches <c>requirements*.txt</c>.</returns>
    internal static bool IsPythonRequirementsFile(string fileName) =>
        fileName.StartsWith(RepositoryProfileConstants.PythonRequirementsPrefix, StringComparison.OrdinalIgnoreCase)
        && fileName.EndsWith(RepositoryProfileConstants.PythonRequirementsExtension, StringComparison.OrdinalIgnoreCase);
}
