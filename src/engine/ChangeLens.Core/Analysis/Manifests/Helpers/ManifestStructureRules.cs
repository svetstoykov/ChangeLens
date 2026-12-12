using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Models;

namespace ChangeLens.Core.Analysis.Manifests.Helpers;

internal static class ManifestStructureRules
{
    internal static ManifestNode? OpenApiVersion(ManifestNode root) => root.Get(ManifestKeys.OpenApi) ?? root.Get(ManifestKeys.Swagger);

    internal static bool IsCloudFormation(ManifestNode root) =>
        root.Get(ManifestKeys.TemplateFormatVersion) is not null || CloudFormationResourceTypes(root)
            .Any(type => type.StartsWith(ManifestKeys.AwsResourcePrefix, StringComparison.Ordinal));

    internal static IEnumerable<string> CloudFormationResourceTypes(ManifestNode root) =>
        PropertiesOf(root.Get(ManifestKeys.Resources)).Values
            .Select(resource => resource.Get(ManifestKeys.ResourceType)?.Scalar)
            .OfType<string>();

    internal static IReadOnlyDictionary<string, ManifestNode> PropertiesOf(ManifestNode? node) =>
        node?.Properties ?? ManifestNode.EmptyProperties;

    internal static IEnumerable<KeyValuePair<string, ManifestNode>> GitLabJobs(ManifestNode root) =>
        root.Properties.Where(entry => !entry.Key.StartsWith('.') && !ManifestKeys.GitLabGlobalKeys.Contains(entry.Key));
}
