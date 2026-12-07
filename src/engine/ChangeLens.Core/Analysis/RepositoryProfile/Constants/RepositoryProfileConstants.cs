namespace ChangeLens.Core.Analysis.RepositoryProfile.Constants;

/// <summary>
///     Provides stable names, patterns, and bounds for repository stack profiling.
/// </summary>
public static class RepositoryProfileConstants
{
    /// <summary>Defines the display name of the C# and .NET ecosystem.</summary>
    public const string DotnetEcosystemName = "C# (.NET)";

    /// <summary>Defines the display name of the TypeScript and JavaScript ecosystem.</summary>
    public const string NodeEcosystemName = "TypeScript / JavaScript";

    /// <summary>Defines the display name of the Python ecosystem.</summary>
    public const string PythonEcosystemName = "Python";

    /// <summary>Defines the display name of the Go ecosystem.</summary>
    public const string GoEcosystemName = "Go";

    /// <summary>Defines the display name of the Rust ecosystem.</summary>
    public const string RustEcosystemName = "Rust";

    /// <summary>Defines the maximum number of manifests parsed for one ecosystem.</summary>
    public const int MaximumManifestsPerEcosystem = 20;

    /// <summary>Defines the maximum number of notable packages published for one ecosystem.</summary>
    public const int MaximumNotablePackagesPerEcosystem = 12;

    /// <summary>Defines the largest manifest byte count parsed as text.</summary>
    public const int MaximumManifestBytes = 64_000;

    /// <summary>Defines the largest declared fact value published for one manifest entry.</summary>
    public const int MaximumFactValueLength = 100;

    /// <summary>Defines the file name of the .NET central package manifest.</summary>
    public const string DotnetCentralPackagesFileName = "Directory.Packages.props";

    /// <summary>Defines the file name of the .NET SDK selection manifest.</summary>
    public const string DotnetGlobalJsonFileName = "global.json";

    /// <summary>Defines the file name of the Node package manifest.</summary>
    public const string NodePackageFileName = "package.json";

    /// <summary>Defines the file name of the TypeScript configuration manifest.</summary>
    public const string NodeTypeScriptConfigFileName = "tsconfig.json";

    /// <summary>Defines the file name of the Python project manifest.</summary>
    public const string PythonProjectFileName = "pyproject.toml";

    /// <summary>Defines the file name of the Python setup configuration manifest.</summary>
    public const string PythonSetupConfigFileName = "setup.cfg";

    /// <summary>Defines the Go module manifest file name.</summary>
    public const string GoModuleFileName = "go.mod";

    /// <summary>Defines the Rust package manifest file name.</summary>
    public const string RustManifestFileName = "Cargo.toml";

    /// <summary>Defines the requirement file prefix used by Python manifests.</summary>
    public const string PythonRequirementsPrefix = "requirements";

    /// <summary>Defines the requirement file extension used by Python manifests.</summary>
    public const string PythonRequirementsExtension = ".txt";
}
