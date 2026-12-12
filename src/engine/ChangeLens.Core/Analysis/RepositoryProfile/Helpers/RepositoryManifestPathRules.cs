using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Git.Helpers;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Provides the file-name patterns that classify repository manifests and container or CI markers.
/// </summary>
internal static class RepositoryManifestPathRules
{
    private static readonly HashSet<string> DotnetExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        RepositoryProfileConstants.CSharpProjectExtension, RepositoryProfileConstants.FSharpProjectExtension, ".sln", ".slnx",
    };

    /// <summary>
    ///     Returns the ecosystem key for a repository-relative manifest path, or <see langword="null" />.
    /// </summary>
    /// <param name="path">The repository-relative path to inspect. Cannot be <see langword="null" />.</param>
    /// <returns>The matching ecosystem key, or <see langword="null" /> when the path is not a recognized manifest.</returns>
    internal static string? EcosystemFor(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var fileName = FileName(path);
        if (SymbolLanguageRules.IsDockerfile(fileName))
        {
            return RepositoryProfileConstants.DockerEcosystemKey;
        }

        if (fileName.EndsWith(RepositoryProfileConstants.PowerShellManifestExtension, StringComparison.OrdinalIgnoreCase))
        {
            return RepositoryProfileConstants.PowerShellEcosystemKey;
        }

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

        if (fileName.Equals(RepositoryProfileConstants.RustManifestFileName, StringComparison.OrdinalIgnoreCase))
        {
            return "rust";
        }

        if (fileName.Equals(RepositoryProfileConstants.JavaMavenManifestFileName, StringComparison.OrdinalIgnoreCase)
            || IsJavaGradleBuildFile(fileName)
            || IsJavaGradleSettingsFile(fileName)
            || IsJavaGradleVersionCatalog(path))
        {
            return "java";
        }

        if (fileName.Equals(RepositoryProfileConstants.CMakeBuildFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.MesonBuildFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.VcpkgManifestFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.ConanTextManifestFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.ConanPythonManifestFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(RepositoryProfileConstants.MakefileName, StringComparison.OrdinalIgnoreCase))
        {
            return "cpp";
        }

        if (fileName.Equals(RepositoryProfileConstants.PhpComposerManifestFileName, StringComparison.OrdinalIgnoreCase))
        {
            return "php";
        }

        if (fileName.Equals(RepositoryProfileConstants.RubyGemfileName, StringComparison.OrdinalIgnoreCase)
            || fileName.EndsWith(RepositoryProfileConstants.RubyGemSpecificationExtension, StringComparison.OrdinalIgnoreCase))
        {
            return "ruby";
        }

        return fileName.Equals(RepositoryProfileConstants.ScalaBuildFileName, StringComparison.OrdinalIgnoreCase) ? "scala" : null;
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
        if (SymbolLanguageRules.IsDockerfile(fileName))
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

    /// <summary>Finds the Gradle project directory identified by its settings or default version catalog.</summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <returns>The directory, an empty string for the repository root, or <see langword="null" /> for other manifests.</returns>
    internal static string? GradleProjectMarkerDirectory(string path)
    {
        if (IsJavaGradleSettingsFile(FileName(path)))
        {
            return DirectoryName(path);
        }

        return IsJavaGradleVersionCatalog(path) ? DirectoryName(DirectoryName(path)) : null;
    }

    /// <summary>Finds the closest Gradle project directory for a manifest.</summary>
    /// <param name="path">The repository-relative Gradle manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="projectDirectories">Directories identified by settings or version catalogs. Cannot be <see langword="null" />.</param>
    /// <returns>The project directory, or the manifest's own directory when no project marker is found.</returns>
    internal static string GradleProjectDirectory(string path, IReadOnlySet<string> projectDirectories)
    {
        var manifestDirectory = GradleProjectMarkerDirectory(path) ?? DirectoryName(path);
        var directory = manifestDirectory;
        while (!projectDirectories.Contains(directory))
        {
            if (directory.Length == 0)
            {
                return manifestDirectory;
            }

            directory = DirectoryName(directory);
        }

        return directory;
    }

    private static string DirectoryName(string path)
    {
        var separator = RepositoryRelativePath.LastSeparatorIndex(path);
        return separator < 0 ? string.Empty : path[..separator];
    }

    private static bool IsJavaGradleBuildFile(string fileName) =>
        fileName.Equals(RepositoryProfileConstants.JavaGradleBuildFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(RepositoryProfileConstants.JavaGradleKotlinBuildFileName, StringComparison.OrdinalIgnoreCase);

    private static bool IsJavaGradleSettingsFile(string fileName) =>
        fileName.Equals(RepositoryProfileConstants.JavaGradleSettingsFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(RepositoryProfileConstants.JavaGradleKotlinSettingsFileName, StringComparison.OrdinalIgnoreCase);

    private static bool IsJavaGradleVersionCatalog(string path) =>
        path.Equals(RepositoryProfileConstants.JavaGradleVersionCatalogPath, StringComparison.OrdinalIgnoreCase)
        || path.EndsWith('/' + RepositoryProfileConstants.JavaGradleVersionCatalogPath, StringComparison.OrdinalIgnoreCase);
}
