namespace ChangeLens.Core.Analysis.Manifests.Constants;

internal static class ManifestEcosystems
{
    internal const string OpenApi = "openapi";
    internal const string CloudFormation = "cloudformation";
    internal const string Compose = "compose";
    internal const string Helm = "helm";
    internal const string GitHubActions = "github-actions";
    internal const string GitLabCi = "gitlab-ci";
    internal const string AzurePipelines = "azure-pipelines";
    internal const string Make = "make";
    internal const string Just = "just";
    internal const string Bazel = "bazel";

    internal static readonly (string Key, string Name)[] Order =
    [
        (OpenApi, "OpenAPI"),
        (CloudFormation, "AWS CloudFormation"),
        (Compose, "Docker Compose"),
        (Helm, "Helm"),
        (GitHubActions, "GitHub Actions"),
        (GitLabCi, "GitLab CI"),
        (AzurePipelines, "Azure Pipelines"),
        (Make, "Make"),
        (Just, "Just"),
        (Bazel, "Bazel"),
    ];
}
