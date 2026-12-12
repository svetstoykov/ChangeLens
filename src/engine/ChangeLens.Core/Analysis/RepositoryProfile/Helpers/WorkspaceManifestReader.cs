using System.Text;
using System.Text.RegularExpressions;
using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Helpers;
using ChangeLens.Core.Analysis.Manifests.Models;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>Extracts monorepo tooling and workspace package declarations from frozen manifests.</summary>
internal static partial class WorkspaceManifestReader
{
    [GeneratedRegex(@"(?m)^[ \t]*module\s*\((?<arguments>[^)]*)\)", RegexOptions.CultureInvariant, SymbolLimits.ParseTimeoutMilliseconds)]
    private static partial Regex BazelModuleCallRegex();

    [GeneratedRegex("""(?:^|,)\s*name\s*=\s*["']([^"']+)["']""", RegexOptions.CultureInvariant)]
    private static partial Regex BazelModuleNameRegex();

    /// <summary>Returns whether a file name identifies a Node workspace manifest.</summary>
    /// <param name="fileName">The manifest file name. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the file is a Node workspace manifest.</returns>
    internal static bool IsNodeWorkspaceManifest(string fileName) =>
        fileName.Equals(WorkspaceManifestConstants.PnpmWorkspaceFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(WorkspaceManifestConstants.LernaFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(WorkspaceManifestConstants.NxFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(WorkspaceManifestConstants.TurboFileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns whether a repository path identifies the Yarn lock file.</summary>
    /// <param name="path">The repository-relative file path. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the path identifies <c>yarn.lock</c>.</returns>
    internal static bool IsYarnLockFile(string path) =>
        Path.GetFileName(path).Equals(WorkspaceManifestConstants.YarnLockFileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns whether a file name identifies a Bazel manifest or package marker.</summary>
    /// <param name="fileName">The manifest file name. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the file is a Bazel manifest or package marker.</returns>
    internal static bool IsBazelManifest(string fileName) =>
        fileName.Equals(WorkspaceManifestConstants.BazelModuleFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(WorkspaceManifestConstants.BazelBuildFileName, StringComparison.OrdinalIgnoreCase)
        || fileName.Equals(WorkspaceManifestConstants.BazelBuildBazelFileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Records facts declared by a workspace manifest.</summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The frozen manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <param name="hasYarnLock">Whether a same-directory frozen Yarn lock file exists.</param>
    /// <returns>A skip reason when the manifest is malformed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts, bool hasYarnLock = false)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(facts);
        var fileName = Path.GetFileName(path);
        if (fileName.Equals(WorkspaceManifestConstants.BazelModuleFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(WorkspaceManifestConstants.BazelBuildFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(WorkspaceManifestConstants.BazelBuildBazelFileName, StringComparison.OrdinalIgnoreCase))
        {
            if (fileName.Equals(WorkspaceManifestConstants.BazelModuleFileName, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var call = BazelModuleCallRegex().Match(StripBazelComments(text));
                    var name = call.Success ? BazelModuleNameRegex().Match(call.Groups["arguments"].Value) : Match.Empty;
                    if (name.Success)
                    {
                        facts.AddPackage(name.Groups[1].Value);
                    }
                }
                catch (RegexMatchTimeoutException)
                {
                    return ManifestDocumentConstants.ParseTimedOut;
                }
            }

            facts.AddManifest(path);
            return null;
        }

        var parseResult = ManifestDocumentParser.Parse(path, text);
        if (parseResult.IsFailure)
        {
            return parseResult.Errors[0].Code;
        }

        var root = parseResult.Data!;
        if (fileName.Equals(WorkspaceManifestConstants.PackageJsonFileName, StringComparison.OrdinalIgnoreCase))
        {
            var workspaces = root.Get(WorkspaceManifestConstants.WorkspacesKey);
            if (workspaces is not { IsSequence: true } && workspaces?.Get(WorkspaceManifestConstants.PackagesKey) is not { IsSequence: true })
            {
                return null;
            }

            facts.AddManifest(path);
            var manager = root.Get(WorkspaceManifestConstants.PackageManagerKey)?.Scalar;
            var label = manager?.StartsWith(WorkspaceManifestConstants.YarnManagerPrefix, StringComparison.OrdinalIgnoreCase) == true
                ? WorkspaceManifestConstants.YarnWorkspacesLabel
                : manager?.StartsWith(WorkspaceManifestConstants.PnpmManagerPrefix, StringComparison.OrdinalIgnoreCase) == true
                    ? WorkspaceManifestConstants.PnpmWorkspacesLabel
                    : manager?.StartsWith(WorkspaceManifestConstants.NpmManagerPrefix, StringComparison.OrdinalIgnoreCase) == true || !hasYarnLock
                        ? WorkspaceManifestConstants.NpmWorkspacesLabel
                        : WorkspaceManifestConstants.YarnWorkspacesLabel;
            facts.AddFramework(label);
            return null;
        }

        if (fileName.Equals(WorkspaceManifestConstants.PnpmWorkspaceFileName, StringComparison.OrdinalIgnoreCase))
        {
            facts.AddManifest(path);
            facts.AddFramework(WorkspaceManifestConstants.PnpmWorkspacesLabel);
        }
        else if (fileName.Equals(WorkspaceManifestConstants.LernaFileName, StringComparison.OrdinalIgnoreCase))
        {
            facts.AddManifest(path);
            facts.AddFramework(WorkspaceManifestConstants.LernaLabel);
        }
        else if (fileName.Equals(WorkspaceManifestConstants.NxFileName, StringComparison.OrdinalIgnoreCase))
        {
            facts.AddManifest(path);
            facts.AddFramework(WorkspaceManifestConstants.NxLabel);
        }
        else if (fileName.Equals(WorkspaceManifestConstants.TurboFileName, StringComparison.OrdinalIgnoreCase))
        {
            facts.AddManifest(path);
            facts.AddFramework(WorkspaceManifestConstants.TurborepoLabel);
        }

        return null;
    }

    /// <summary>Reads declared workspace globs from a package.json, pnpm, or Lerna manifest.</summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The frozen manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">The token to observe while parsing the manifest.</param>
    /// <returns>The declared workspace package globs.</returns>
    /// <exception cref="OperationCanceledException">The cancellation token is canceled.</exception>
    internal static Result<IReadOnlyList<string>> ReadWorkspacePatterns(
        string path,
        string text,
        CancellationToken cancellationToken = default)
    {
        var parsed = ManifestDocumentParser.Parse(path, text, cancellationToken);
        if (parsed.IsFailure)
        {
            return Result.ErrorFromResult<IReadOnlyList<string>>(parsed);
        }

        var root = parsed.Data!;
        var fileName = Path.GetFileName(path);
        var patterns = fileName.Equals(WorkspaceManifestConstants.PackageJsonFileName, StringComparison.OrdinalIgnoreCase)
            ? ReadPackageJsonPatterns(root)
            : ReadArrayPatterns(root.Get(WorkspaceManifestConstants.PackagesKey));
        return Result.Success<IReadOnlyList<string>>(patterns);
    }

    private static string[] ReadPackageJsonPatterns(ManifestNode root)
    {
        var workspaces = root.Get(WorkspaceManifestConstants.WorkspacesKey);
        if (workspaces is null)
        {
            return [];
        }

        return workspaces.IsSequence ? ReadArrayPatterns(workspaces) : ReadArrayPatterns(workspaces.Get(WorkspaceManifestConstants.PackagesKey));
    }

    private static string[] ReadArrayPatterns(ManifestNode? node) => node is { IsSequence: true }
        ? node.Items.Select(item => item.Scalar?.Trim()).Where(pattern => !string.IsNullOrWhiteSpace(pattern)).Select(pattern => pattern!).ToArray()
        : [];

    private static string StripBazelComments(string text)
    {
        var result = new StringBuilder(text.Length);
        var quote = '\0';
        var escaped = false;
        var inComment = false;
        foreach (var character in text)
        {
            if (inComment)
            {
                if (character == '\n')
                {
                    inComment = false;
                    result.Append(character);
                }

                continue;
            }

            if (quote != '\0')
            {
                result.Append(character);
                if (escaped)
                {
                    escaped = false;
                }
                else if (character == '\\')
                {
                    escaped = true;
                }
                else if (character == quote)
                {
                    quote = '\0';
                }

                continue;
            }

            if (character == '#')
            {
                inComment = true;
            }
            else
            {
                if (character is '\'' or '"')
                {
                    quote = character;
                }

                result.Append(character);
            }
        }

        return result.ToString();
    }
}
