using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Git.Helpers;

namespace ChangeLens.Core.Analysis.Manifests.Helpers;

internal static class ManifestPathRules
{
    internal static string? KnownEcosystem(string path)
    {
        var fileName = path[(RepositoryRelativePath.LastSeparatorIndex(path) + 1)..];
        var extension = Path.GetExtension(fileName);
        var stem = fileName[..^extension.Length];
        var yaml = IsYaml(extension);
        if ((yaml || Matches(extension, ManifestDocumentConstants.JsonExtension))
            && (Matches(stem, ManifestFileNames.OpenApi) || Matches(stem, ManifestFileNames.Swagger)
                || stem.EndsWith(ManifestFileNames.OpenApiSuffix, StringComparison.OrdinalIgnoreCase)))
        {
            return ManifestEcosystems.OpenApi;
        }

        if (yaml && (Matches(stem, ManifestFileNames.Compose)
            || stem.StartsWith(ManifestFileNames.DockerComposePrefix, StringComparison.OrdinalIgnoreCase)))
        {
            return ManifestEcosystems.Compose;
        }

        if (Matches(fileName, ManifestFileNames.HelmChart))
        {
            return ManifestEcosystems.Helm;
        }

        if (yaml && InDirectory(path, ManifestFileNames.WorkflowsDirectory))
        {
            return ManifestEcosystems.GitHubActions;
        }

        if (Matches(fileName, ManifestFileNames.GitLabCi))
        {
            return ManifestEcosystems.GitLabCi;
        }

        if ((yaml && Matches(stem, ManifestFileNames.AzurePipelines))
            || (Matches(extension, ManifestFileNames.Yml) && InDirectory(path, ManifestFileNames.AzurePipelinesDirectory)))
        {
            return ManifestEcosystems.AzurePipelines;
        }

        if (Matches(fileName, RepositoryProfileConstants.MakefileName) || Matches(fileName, ManifestFileNames.GnuMakefile)
            || Matches(extension, ManifestFileNames.MakeFragment))
        {
            return ManifestEcosystems.Make;
        }

        return Matches(fileName, ManifestFileNames.Justfile) || Matches(fileName, ManifestFileNames.HiddenJustfile)
            ? ManifestEcosystems.Just
            : null;
    }

    internal static bool IsCloudFormationCandidate(string path)
    {
        var extension = Path.GetExtension(path);
        return IsYaml(extension) || Matches(extension, ManifestDocumentConstants.JsonExtension) || Matches(extension, ManifestFileNames.Template);
    }

    private static bool IsYaml(string extension) => Matches(extension, ManifestFileNames.Yaml) || Matches(extension, ManifestFileNames.Yml);

    private static bool InDirectory(string path, string directory) =>
        path.StartsWith(directory, StringComparison.Ordinal) && RepositoryRelativePath.LastSeparatorIndex(path) == directory.Length - 1;

    private static bool Matches(string value, string expected) => value.Equals(expected, StringComparison.OrdinalIgnoreCase);
}
