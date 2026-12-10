using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.RepositoryProfile.Models;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.RepositoryProfile;

/// <summary>
///     Verifies repository stack profiling against real frozen Git fixtures.
/// </summary>
public sealed class RepositoryProfileServiceIntegrationTests
{
    /// <summary>
    ///     Asynchronously detects all five ecosystems and their declared facts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsFiveEcosystemsAndDeclaredFacts()
    {
        using var repository = new TemporaryGitRepository();
        var files = new List<(string Path, string Content)>
        {
            ("src/Api/Api.csproj", """
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="RabbitMQ.Client" Version="7.0.0" />
    <PackageReference Include="xunit" Version="2.9.0" />
  </ItemGroup>
</Project>
"""),
            ("ui/package.json", """
{
  "dependencies": { "react": "^18.0.0", "vite": "^5.0.0" },
  "devDependencies": { "typescript": "^5.0.0", "vitest": "^2.0.0" }
}
"""),
            ("ui/tsconfig.json", "{ \"compilerOptions\": { \"strict\": true } }"),
            ("pyproject.toml", """
[project]
requires-python = ">=3.11"
dependencies = ["fastapi>=0.100", "pytest>=8"]
"""),
            ("go.mod", """
module example.com/payment

go 1.22

require (
    github.com/gin-gonic/gin v1.9.0
)
"""),
            ("payment_test.go", "package payment\n"),
            ("Cargo.toml", """
[package]
name = "app"
edition = "2021"

[dependencies]
tauri = "2"
serde = "1"

[dev-dependencies]
tokio = "1"
"""),
            ("tests/payment.rs", "#[test]\nfn pays() {}\n"),
            ("Dockerfile", "FROM scratch\n"),
            (".github/workflows/ci.yml", "name: ci\n"),
        };
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed stack", files);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        Assert.Equal(5, profile.EcosystemCount);
        var dotnet = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == RepositoryProfileConstants.DotnetEcosystemName);
        Assert.Contains("net10.0", dotnet.Runtimes);
        Assert.Contains("ASP.NET Core", dotnet.Frameworks);
        Assert.Contains("xUnit", dotnet.TestFrameworks);
        Assert.Contains("RabbitMQ.Client", dotnet.NotablePackages);
        Assert.Contains("src/Api/Api.csproj", dotnet.ManifestPaths);
        var node = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == RepositoryProfileConstants.NodeEcosystemName);
        Assert.Contains("TypeScript", node.Runtimes);
        Assert.Contains("React", node.Frameworks);
        Assert.Contains("Vite", node.Frameworks);
        Assert.Contains("Vitest", node.TestFrameworks);
        Assert.Contains("react", node.NotablePackages);
        var python = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == RepositoryProfileConstants.PythonEcosystemName);
        Assert.Contains(">=3.11", python.Runtimes);
        Assert.Contains("FastAPI", python.Frameworks);
        Assert.Contains("pytest", python.TestFrameworks);
        var go = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == RepositoryProfileConstants.GoEcosystemName);
        Assert.Contains("1.22", go.Runtimes);
        Assert.Contains("Gin", go.Frameworks);
        Assert.Contains("gin", go.NotablePackages);
        Assert.Contains("testing", go.TestFrameworks);
        var rust = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == RepositoryProfileConstants.RustEcosystemName);
        Assert.Contains("2021", rust.Runtimes);
        Assert.Contains("Tauri", rust.Frameworks);
        Assert.Contains("Serde", rust.Frameworks);
        Assert.Contains("Tokio", rust.Frameworks);
        Assert.Contains("built-in", rust.TestFrameworks);
        Assert.Contains("Dockerfile", profile.Markers);
        Assert.Contains(".github/workflows/ci.yml", profile.Markers);
        Assert.Contains(".NET 10", profile.StackSummary);
        Assert.Contains("xUnit", profile.StackSummary);
        Assert.Contains("TypeScript", profile.StackSummary);
        Assert.Contains("React", profile.StackSummary);
        Assert.True(profile.ManifestCount >= 6);
    }

    /// <summary>
    ///     Asynchronously reports AVA when a Node manifest declares it as a development dependency.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_ReportsAvaFromNodeDevDependencies()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed ava manifest", [
            ("package.json", """
{
  "scripts": { "test": "xo && ava" },
  "devDependencies": { "ava": "^6.0.0", "playwright": "^1.40.0" }
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var node = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Contains("AVA", node.TestFrameworks);
        Assert.Contains("Playwright", node.TestFrameworks);
    }

    /// <summary>
    ///     Asynchronously reports TUnit from central package management only for TUnit packages.
    /// </summary>
    /// <param name="packageName">The package declared in the central package file.</param>
    /// <param name="expectsTUnit">Whether the package is a TUnit package.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("TUnit", true)]
    [InlineData("TUnit.Core", true)]
    [InlineData("Fortunit.Client", false)]
    public async Task AnalyzeAsync_ReportsTUnitFromCentralPackages(string packageName, bool expectsTUnit)
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed central packages", [
            ("src/Directory.Packages.props", $"""
<Project>
  <ItemGroup>
    <PackageVersion Include="{packageName}" Version="0.25.21" />
  </ItemGroup>
</Project>
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var dotnet = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal(expectsTUnit ? ["TUnit"] : [], dotnet.TestFrameworks);
    }

    /// <summary>
    ///     Asynchronously enforces the manifest and package caps with deterministic ordering.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_EnforcesManifestAndPackageCapsDeterministically()
    {
        using var repository = new TemporaryGitRepository();
        var files = new List<(string Path, string Content)>();
        for (var index = 0; index < 25; index++)
        {
            files.Add(($"projects/p{index:00}/App.csproj", $"""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup><PackageReference Include="Package{index:00}" Version="1.0.0" /></ItemGroup>
</Project>
"""));
        }

        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed projects", files);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());
        var path = Path.GetFullPath(repository.RootPath);

        var first = await service.AnalyzeAsync(path, snapshot, TestContext.Current.CancellationToken);
        var second = await service.AnalyzeAsync(path, snapshot, TestContext.Current.CancellationToken);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(first.Data);
        var dotnet = Assert.Single(profile.Ecosystems);
        Assert.Equal(RepositoryProfileConstants.MaximumManifestsPerEcosystem, dotnet.ManifestPaths.Count);
        Assert.Contains("projects/p00/App.csproj", dotnet.ManifestPaths);
        Assert.Contains("projects/p19/App.csproj", dotnet.ManifestPaths);
        Assert.DoesNotContain("projects/p20/App.csproj", dotnet.ManifestPaths);
        Assert.Equal(RepositoryProfileConstants.MaximumNotablePackagesPerEcosystem, dotnet.NotablePackages.Count);
        Assert.Equal("Package00", dotnet.NotablePackages[0]);
        Assert.Equal("Package11", dotnet.NotablePackages[^1]);
        var repeat = Assert.IsType<RepositoryStackProfile>(second.Data);
        Assert.Equal(dotnet.ManifestPaths, repeat.Ecosystems[0].ManifestPaths);
        Assert.Equal(dotnet.NotablePackages, repeat.Ecosystems[0].NotablePackages);
    }

    /// <summary>
    ///     Asynchronously reads the captured manifest rather than the live working-tree copy.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_ReadsCapturedManifestNotWorktree()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed captured manifest", [
            ("app/App.csproj", """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
</Project>
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        repository.WriteFile("app/App.csproj", """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup>
</Project>
""");
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var dotnet = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Contains("net10.0", dotnet.Runtimes);
        Assert.DoesNotContain("net8.0", dotnet.Runtimes);
    }

    /// <summary>
    ///     Asynchronously rejects a .NET manifest that declares internal entities and never expands them.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_RejectsDotnetManifestWithEntityExpansion()
    {
        using var repository = new TemporaryGitRepository();
        var hostile = """
<?xml version="1.0"?>
<!DOCTYPE Project [
  <!ENTITY a "AAAAAAAAAA">
  <!ENTITY b "&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;">
  <!ENTITY c "&b;&b;&b;&b;&b;&b;&b;&b;&b;&b;">
  <!ENTITY d "&c;&c;&c;&c;&c;&c;&c;&c;&c;&c;">
]>
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>&d;</TargetFramework></PropertyGroup>
</Project>
""";
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed hostile manifest", [
            ("hostile/Hostile.csproj", hostile),
            ("app/App.csproj", """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
</Project>
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var dotnet = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal(["net10.0"], dotnet.Runtimes);
        Assert.Contains("hostile/Hostile.csproj", dotnet.ManifestPaths);
        Assert.All(dotnet.Runtimes, runtime => Assert.True(runtime.Length <= RepositoryProfileConstants.MaximumFactValueLength));
    }

    /// <summary>
    ///     Asynchronously skips oversize manifests and paths excluded by the shared path rules.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_SkipsOversizeAndExcludedManifests()
    {
        using var repository = new TemporaryGitRepository();
        var oversize = string.Concat(Enumerable.Repeat(" ", 70_000))
            + "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>";
        var files = new List<(string Path, string Content)>
        {
            ("huge/Huge.csproj", oversize),
            ("node_modules/pkg/Excluded.csproj", """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net6.0</TargetFramework></PropertyGroup>
</Project>
"""),
            ("app/App.csproj", """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
</Project>
"""),
        };
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed manifests", files);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var dotnet = Assert.Single(profile.Ecosystems);
        Assert.Equal(["app/App.csproj"], dotnet.ManifestPaths);
        Assert.DoesNotContain("net8.0", dotnet.Runtimes);
        Assert.DoesNotContain("net6.0", dotnet.Runtimes);
        Assert.Contains("net10.0", dotnet.Runtimes);
    }
}
