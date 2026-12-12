using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Helpers;
using ChangeLens.Core.Analysis.Manifests.Models;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>Reads declared facts from structured ecosystem manifests.</summary>
internal static class StructuredManifestReader
{
    internal static string? Read(string ecosystem, string path, ManifestNode root, EcosystemFactsBuilder facts)
    {
        if (!root.IsMapping)
        {
            return "manifest root is not a mapping";
        }

        switch (ecosystem)
        {
            case ManifestEcosystems.OpenApi:
                var version = ManifestStructureRules.OpenApiVersion(root);
                if (version is null)
                {
                    return "OpenAPI version key was not found";
                }

                facts.AddRuntime(version.Scalar ?? string.Empty);
                AddPackage(facts, root.Get(ManifestKeys.Info)?.Get(ManifestKeys.Title));
                AddPackage(facts, root.Get(ManifestKeys.Info)?.Get(ManifestKeys.Version));
                break;
            case ManifestEcosystems.CloudFormation:
                if (!ManifestStructureRules.IsCloudFormation(root))
                {
                    return "CloudFormation root keys were not found";
                }

                foreach (var type in ManifestStructureRules.CloudFormationResourceTypes(root))
                {
                    facts.AddPackage(type);
                }

                break;
            case ManifestEcosystems.Compose:
                foreach (var service in ManifestStructureRules.PropertiesOf(root.Get(ManifestKeys.Services)).Values)
                {
                    AddPackage(facts, service.Get(ManifestKeys.Image));
                }

                break;
            case ManifestEcosystems.Helm:
                facts.AddRuntime(root.Get(ManifestKeys.ApiVersion)?.Scalar ?? string.Empty);
                facts.AddRuntime(root.Get(ManifestKeys.AppVersion)?.Scalar ?? string.Empty);
                foreach (var dependency in root.Get(ManifestKeys.Dependencies)?.Items ?? [])
                {
                    AddPackage(facts, dependency.Get(ManifestKeys.Name));
                }

                break;
            case ManifestEcosystems.GitHubActions:
                foreach (var job in ManifestStructureRules.PropertiesOf(root.Get(ManifestKeys.Jobs)).Values)
                {
                    AddAction(facts, job);
                    foreach (var step in job.Get(ManifestKeys.Steps)?.Items ?? [])
                    {
                        AddAction(facts, step);
                    }
                }

                break;
            case ManifestEcosystems.GitLabCi:
                AddGitLabFacts(root, facts);
                break;
            case ManifestEcosystems.AzurePipelines:
                AddAzureTasks(root, facts);
                break;
        }

        facts.AddManifest(path);
        return null;
    }

    private static void AddPackage(EcosystemFactsBuilder facts, ManifestNode? node)
    {
        if (node?.Scalar is { } value)
        {
            facts.AddPackage(value);
        }
    }

    private static void AddAction(EcosystemFactsBuilder facts, ManifestNode node)
    {
        if (node.Get(ManifestKeys.Uses)?.Scalar is { } reference)
        {
            var separator = reference.IndexOf('@');
            facts.AddPackage(separator < 0 ? reference : reference[..separator]);
        }
    }

    private static void AddGitLabFacts(ManifestNode root, EcosystemFactsBuilder facts)
    {
        var include = root.Get(ManifestKeys.Include);
        if (include is not null)
        {
            foreach (var target in include.IsSequence ? include.Items : [include])
            {
                AddPackage(facts, target);
                foreach (var key in ManifestKeys.GitLabIncludeTargets)
                {
                    var value = target.Get(key);
                    AddPackage(facts, value);
                    foreach (var item in value?.Items ?? [])
                    {
                        AddPackage(facts, item);
                    }
                }
            }
        }

        AddGitLabImage(root, facts);
        if (root.Get(ManifestKeys.Default) is { } defaults)
        {
            AddGitLabImage(defaults, facts);
        }

        foreach (var (_, job) in ManifestStructureRules.GitLabJobs(root))
        {
            AddGitLabImage(job, facts);
        }
    }

    private static void AddGitLabImage(ManifestNode node, EcosystemFactsBuilder facts)
    {
        var image = node.Get(ManifestKeys.Image);
        AddPackage(facts, image?.Get(ManifestKeys.Name) ?? image);
    }

    private static void AddAzureTasks(ManifestNode root, EcosystemFactsBuilder facts)
    {
        var pending = new Stack<(ManifestNode Node, bool InSteps)>();
        pending.Push((root, false));
        while (pending.TryPop(out var entry))
        {
            foreach (var (key, child) in entry.Node.Properties)
            {
                var inSteps = key == ManifestKeys.Steps
                    || (entry.InSteps && key.StartsWith(ManifestKeys.AzureExpressionPrefix, StringComparison.Ordinal));
                pending.Push((child, inSteps));
            }

            foreach (var item in entry.Node.Items)
            {
                if (entry.InSteps)
                {
                    AddPackage(facts, item.Get(ManifestKeys.Task));
                }

                pending.Push((item, entry.InSteps));
            }
        }
    }
}
