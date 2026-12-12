namespace ChangeLens.Core.Analysis.RepositoryProfile.Constants;

/// <summary>
///     Provides stable names, patterns, and bounds for repository stack profiling.
/// </summary>
public static class RepositoryProfileConstants
{
    internal const string CSharpProjectExtension = ".csproj";
    internal const string FSharpProjectExtension = ".fsproj";
    internal const string FSharpEcosystemName = "F# (.NET)";
    internal const string MixedDotnetEcosystemName = "C# / F# (.NET)";
    internal const string MsBuildPropertyReferenceMarker = "$(";
    internal const string ExpectoFrameworkName = "Expecto";
    internal const string KotlinEcosystemName = "Kotlin";
    internal const string KotlinEcosystemKey = "kotlin";
    internal const string KotlinGradlePluginPrefix = "org.jetbrains.kotlin.";
    internal const string KotlinPackageGroup = "org.jetbrains.kotlin";
    internal const string KotlinStandardLibraryPackage = "kotlin-stdlib";
    internal const string KotestFrameworkName = "Kotest";
    internal const string KotestPackageGroup = "io.kotest";
    internal const string AndroidGradlePluginPrefix = "com.android.";
    internal const string PowerShellEcosystemName = "PowerShell";
    internal const string PowerShellEcosystemKey = "powershell";
    internal const string PowerShellManifestExtension = ".psd1";
    internal const string PowerShellVersionProperty = "PowerShellVersion";
    internal const string PowerShellRootModuleProperty = "RootModule";
    internal const string PowerShellRequiredModulesProperty = "RequiredModules";
    internal const string PowerShellModuleNameProperty = "ModuleName";
    internal const string PesterFrameworkName = "Pester";
    internal const string DockerEcosystemName = "Docker";
    internal const string DockerEcosystemKey = "docker";
    internal const string DockerFromInstruction = "FROM";
    internal const string DockerStageAliasKeyword = "AS";
    internal const string DockerInstructionOptionPrefix = "--";
    internal const string DockerEscapeDirective = "escape";
    internal const int MaximumDockerBaseImages = 12;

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

    /// <summary>Defines the display name of the Java ecosystem.</summary>
    public const string JavaEcosystemName = "Java";

    /// <summary>Defines the display name of the C and C++ ecosystem.</summary>
    public const string CppEcosystemName = "C / C++";

    /// <summary>Defines the display name of the PHP ecosystem.</summary>
    public const string PhpEcosystemName = "PHP";

    /// <summary>Defines the display name of the Ruby ecosystem.</summary>
    public const string RubyEcosystemName = "Ruby";

    /// <summary>Defines the display name of the Shell ecosystem.</summary>
    public const string ShellEcosystemName = "Shell";

    /// <summary>Defines the display name of the Scala ecosystem.</summary>
    public const string ScalaEcosystemName = "Scala";

    /// <summary>Defines the Spring Boot display name.</summary>
    public const string SpringBootFrameworkName = "Spring Boot";

    /// <summary>Defines the Quarkus display name.</summary>
    public const string QuarkusFrameworkName = "Quarkus";

    /// <summary>Defines the Micronaut display name.</summary>
    public const string MicronautFrameworkName = "Micronaut";

    /// <summary>Defines the Android display name.</summary>
    public const string AndroidFrameworkName = "Android";

    /// <summary>Defines the JUnit display name.</summary>
    public const string JUnitFrameworkName = "JUnit";

    /// <summary>Defines the TestNG display name.</summary>
    public const string TestNgFrameworkName = "TestNG";

    /// <summary>Defines the GoogleTest display name.</summary>
    public const string GoogleTestFrameworkName = "GoogleTest";

    /// <summary>Defines the Catch2 display name.</summary>
    public const string Catch2FrameworkName = "Catch2";

    /// <summary>Defines the CTest display name.</summary>
    public const string CTestFrameworkName = "CTest";

    /// <summary>Defines the Unity display name.</summary>
    public const string UnityFrameworkName = "Unity";

    /// <summary>Defines the Check display name.</summary>
    public const string CheckFrameworkName = "Check";

    /// <summary>Defines the Laravel display name.</summary>
    public const string LaravelFrameworkName = "Laravel";

    /// <summary>Defines the Symfony display name.</summary>
    public const string SymfonyFrameworkName = "Symfony";

    /// <summary>Defines the PHPUnit display name.</summary>
    public const string PhpUnitFrameworkName = "PHPUnit";

    /// <summary>Defines the Pest display name.</summary>
    public const string PestFrameworkName = "Pest";

    /// <summary>Defines the Rails display name.</summary>
    public const string RailsFrameworkName = "Rails";

    /// <summary>Defines the Sinatra display name.</summary>
    public const string SinatraFrameworkName = "Sinatra";

    /// <summary>Defines the Hanami display name.</summary>
    public const string HanamiFrameworkName = "Hanami";

    /// <summary>Defines the RSpec display name.</summary>
    public const string RSpecFrameworkName = "RSpec";

    /// <summary>Defines the Minitest display name.</summary>
    public const string MinitestFrameworkName = "Minitest";

    /// <summary>Defines the Akka display name.</summary>
    public const string AkkaFrameworkName = "Akka";

    /// <summary>Defines the Pekko display name.</summary>
    public const string PekkoFrameworkName = "Pekko";

    /// <summary>Defines the Play display name.</summary>
    public const string PlayFrameworkName = "Play";

    /// <summary>Defines the http4s display name.</summary>
    public const string Http4sFrameworkName = "http4s";

    /// <summary>Defines the ZIO display name.</summary>
    public const string ZioFrameworkName = "ZIO";

    /// <summary>Defines the Cats Effect display name.</summary>
    public const string CatsEffectFrameworkName = "Cats Effect";

    /// <summary>Defines the ScalaTest display name.</summary>
    public const string ScalaTestFrameworkName = "ScalaTest";

    /// <summary>Defines the MUnit display name.</summary>
    public const string MUnitFrameworkName = "MUnit";

    /// <summary>Defines the Bats display name.</summary>
    public const string BatsFrameworkName = "Bats";

    /// <summary>Defines the Astro display name.</summary>
    public const string AstroFrameworkName = "Astro";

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

    /// <summary>Defines the Java Maven manifest file name.</summary>
    public const string JavaMavenManifestFileName = "pom.xml";

    /// <summary>Defines the Java Gradle build file name.</summary>
    public const string JavaGradleBuildFileName = "build.gradle";

    /// <summary>Defines the Java Kotlin Gradle build file name.</summary>
    public const string JavaGradleKotlinBuildFileName = "build.gradle.kts";

    /// <summary>Defines the Java Gradle settings file name.</summary>
    public const string JavaGradleSettingsFileName = "settings.gradle";

    /// <summary>Defines the Java Kotlin Gradle settings file name.</summary>
    public const string JavaGradleKotlinSettingsFileName = "settings.gradle.kts";

    /// <summary>Defines the Gradle version catalog path.</summary>
    public const string JavaGradleVersionCatalogPath = "gradle/libs.versions.toml";

    /// <summary>Defines the Scala sbt build file name.</summary>
    public const string ScalaBuildFileName = "build.sbt";

    /// <summary>Defines the CMake build file name.</summary>
    public const string CMakeBuildFileName = "CMakeLists.txt";

    /// <summary>Defines the Meson build file name.</summary>
    public const string MesonBuildFileName = "meson.build";

    /// <summary>Defines the vcpkg manifest file name.</summary>
    public const string VcpkgManifestFileName = "vcpkg.json";

    /// <summary>Defines the Conan text manifest file name.</summary>
    public const string ConanTextManifestFileName = "conanfile.txt";

    /// <summary>Defines the Conan Python manifest file name.</summary>
    public const string ConanPythonManifestFileName = "conanfile.py";

    /// <summary>Defines the Make build file name.</summary>
    public const string MakefileName = "Makefile";

    /// <summary>Defines the PHP Composer manifest file name.</summary>
    public const string PhpComposerManifestFileName = "composer.json";

    /// <summary>Defines the Ruby dependency manifest file name.</summary>
    public const string RubyGemfileName = "Gemfile";

    /// <summary>Defines the Ruby gem specification file extension.</summary>
    public const string RubyGemSpecificationExtension = ".gemspec";

    /// <summary>Defines the Bats test file extension.</summary>
    public const string ShellBatsFileExtension = ".bats";

    /// <summary>Defines the requirement file prefix used by Python manifests.</summary>
    public const string PythonRequirementsPrefix = "requirements";

    /// <summary>Defines the requirement file extension used by Python manifests.</summary>
    public const string PythonRequirementsExtension = ".txt";
}
