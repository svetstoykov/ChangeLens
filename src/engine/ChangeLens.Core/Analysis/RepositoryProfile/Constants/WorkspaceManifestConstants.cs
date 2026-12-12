namespace ChangeLens.Core.Analysis.RepositoryProfile.Constants;

/// <summary>Stable workspace manifest names and fact labels.</summary>
internal static class WorkspaceManifestConstants
{
    /// <summary>The Node package manifest file name.</summary>
    internal const string WorkspacesKey = "workspaces";
    internal const string PackagesKey = "packages";
    internal const string PackageManagerKey = "packageManager";
    internal const string YarnManagerPrefix = "yarn@";
    internal const string PnpmManagerPrefix = "pnpm@";
    internal const string NpmManagerPrefix = "npm@";

    internal const string PackageJsonFileName = "package.json";
    /// <summary>The Yarn lock file name.</summary>
    internal const string YarnLockFileName = "yarn.lock";
    /// <summary>The pnpm workspace declaration file name.</summary>
    internal const string PnpmWorkspaceFileName = "pnpm-workspace.yaml";
    /// <summary>The Lerna configuration file name.</summary>
    internal const string LernaFileName = "lerna.json";
    /// <summary>The Nx configuration file name.</summary>
    internal const string NxFileName = "nx.json";
    /// <summary>The Turborepo configuration file name.</summary>
    internal const string TurboFileName = "turbo.json";
    /// <summary>The Bazel module declaration file name.</summary>
    internal const string BazelModuleFileName = "MODULE.bazel";
    /// <summary>The Bazel package marker file name.</summary>
    internal const string BazelBuildFileName = "BUILD";
    /// <summary>The Bazel package marker file name with its extension.</summary>
    internal const string BazelBuildBazelFileName = "BUILD.bazel";
    /// <summary>The pnpm workspace profile label.</summary>
    internal const string PnpmWorkspacesLabel = "pnpm workspaces";
    /// <summary>The npm workspace profile label.</summary>
    internal const string NpmWorkspacesLabel = "npm workspaces";
    /// <summary>The Yarn workspace profile label.</summary>
    internal const string YarnWorkspacesLabel = "Yarn workspaces";
    /// <summary>The Lerna profile label.</summary>
    internal const string LernaLabel = "Lerna";
    /// <summary>The Nx profile label.</summary>
    internal const string NxLabel = "Nx";
    /// <summary>The Turborepo profile label.</summary>
    internal const string TurborepoLabel = "Turborepo";
}
