namespace ChangeLens.Core.Analysis.Manifests.Constants;

internal static class ManifestKeys
{
    internal const string OpenApi = "openapi";
    internal const string Swagger = "swagger";
    internal const string Info = "info";
    internal const string Title = "title";
    internal const string Version = "version";
    internal const string Paths = "paths";
    internal const string Components = "components";
    internal const string Schemas = "schemas";
    internal const string Definitions = "definitions";
    internal const string TemplateFormatVersion = "AWSTemplateFormatVersion";
    internal const string AwsResourcePrefix = "AWS::";
    internal const string Resources = "Resources";
    internal const string ResourceType = "Type";
    internal const string Parameters = "Parameters";
    internal const string Outputs = "Outputs";
    internal const string Services = "services";
    internal const string Image = "image";
    internal const string ApiVersion = "apiVersion";
    internal const string AppVersion = "appVersion";
    internal const string Dependencies = "dependencies";
    internal const string Name = "name";
    internal const string Jobs = "jobs";
    internal const string Steps = "steps";
    internal const string Uses = "uses";
    internal const string Id = "id";
    internal const string Include = "include";
    internal const string GitLabSpec = "spec";
    internal const string Default = "default";
    internal const string Stages = "stages";
    internal const string Stage = "stage";
    internal const string Job = "job";
    internal const string Deployment = "deployment";
    internal const string Task = "task";
    internal const string AzureExpressionPrefix = "${{";

    internal static readonly HashSet<string> HttpOperations = new(StringComparer.Ordinal)
    {
        "get", "put", "post", "delete", "options", "head", "patch", "trace", "query",
    };

    internal static readonly HashSet<string> GitLabGlobalKeys = new(StringComparer.Ordinal)
    {
        "after_script", "before_script", "cache", Default, Image, Include, Services, GitLabSpec, Stages, "types", "variables", "workflow",
    };

    internal static readonly string[] GitLabIncludeTargets = ["local", "remote", "template", "component", "file", "project"];
}
