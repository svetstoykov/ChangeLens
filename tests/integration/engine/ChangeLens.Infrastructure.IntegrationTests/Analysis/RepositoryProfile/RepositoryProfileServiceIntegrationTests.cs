using ChangeLens.Core.Analysis.RepositoryProfile.Services;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.RepositoryProfile.Models;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;
using ChangeLens.IntegrationTests.Support;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.RepositoryProfile;

/// <summary>
///     Verifies repository stack profiling against real frozen Git fixtures.
/// </summary>
public sealed class RepositoryProfileServiceIntegrationTests
{
    /// <summary>Defines one frozen manifest fixture and its exact structured ecosystem facts per case.</summary>
    public static TheoryData<string, string, string, string[], string[]> StructuredManifestRows => new()
    {
        {
            "OpenAPI", "openapi/service.openapi.yaml",
            "openapi: 3.1.0\ninfo:\n  title: Billing API\n  version: 2.4.0\n",
            ["3.1.0"], ["2.4.0", "Billing API"]
        },
        {
            "OpenAPI", "api/swagger.json",
            "{\n  \"swagger\": \"2.0\",\n  \"info\": {\n    \"title\": \"Pet API\",\n    \"version\": \"1.1.0\"\n  }\n}\n",
            ["2.0"], ["1.1.0", "Pet API"]
        },
        {
            "AWS CloudFormation", "infra/stack.template",
            "AWSTemplateFormatVersion: '2010-09-09'\nResources:\n  Bucket:\n    Type: AWS::S3::Bucket\n  Queue:\n    Type: AWS::SQS::Queue\n",
            [], ["AWS::S3::Bucket", "AWS::SQS::Queue"]
        },
        {
            "Docker Compose", "compose.yaml", "services:\n  api:\n    image: example/api:1\n",
            [], ["example/api:1"]
        },
        {
            "Helm", "chart/Chart.yaml", "apiVersion: v2\nappVersion: '1.2'\ndependencies:\n  - name: redis\n",
            ["1.2", "v2"], ["redis"]
        },
        {
            "GitHub Actions", ".github/workflows/ci.yml",
            "jobs:\n  build:\n    uses: org/build@v2\n    steps:\n      - uses: actions/checkout@v4\n      - uses: org/lint\n",
            [], ["actions/checkout", "org/build", "org/lint"]
        },
        {
            "GitLab CI", ".gitlab-ci.yml",
            "include:\n  - project: shared/pipeline\n    file: /ci.yml\nimage: alpine:3.20\nbuild:\n  image: example/build:2\n",
            [], ["/ci.yml", "alpine:3.20", "example/build:2", "shared/pipeline"]
        },
        {
            "Azure Pipelines", "azure-pipelines.yml", "steps:\n  - task: UseDotNet@2\n  - task: NodeTool@0\n",
            [], ["NodeTool@0", "UseDotNet@2"]
        },
    };

    /// <summary>
    ///     Asynchronously detects the declared facts of seven ecosystems.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsSevenEcosystemsAndDeclaredFacts()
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
        Assert.Equal(7, profile.EcosystemCount);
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
        var workflows = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == "GitHub Actions");
        Assert.Contains(".github/workflows/ci.yml", workflows.ManifestPaths);
        Assert.DoesNotContain(".github/workflows/ci.yml", profile.Markers);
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
    ///     Asynchronously detects Java facts from Maven, Gradle, and a nested Gradle version catalog.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsJavaBuildManifestsAndVersionCatalog()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed java manifests", [
            ("pom.xml", """
<project>
  <modelVersion>4.0.0</modelVersion>
  <groupId>org.example</groupId><artifactId>billing</artifactId><version>1.0</version>
  <properties><maven.compiler.release>17</maven.compiler.release></properties>
  <dependencies>
    <dependency><groupId>io.quarkus</groupId><artifactId>quarkus-rest</artifactId><version>3.9.4</version></dependency>
    <dependency><groupId>org.junit.jupiter</groupId><artifactId>junit-jupiter</artifactId><version>5.10.2</version><scope>test</scope></dependency>
  </dependencies>
</project>
"""),
            ("services/api/build.gradle", """
plugins {
    id 'java'
    id 'org.springframework.boot' version '3.2.0'
}
java { sourceCompatibility = JavaVersion.VERSION_21 }
dependencies {
    implementation 'org.scala-lang:scala-library:2.13.12'
    testImplementation 'org.testng:testng:7.10.2'
}
"""),
            ("services/api/gradle/libs.versions.toml", """
[versions]
jackson = "2.17.0"
[libraries]
jackson = { module = "com.fasterxml.jackson.core:jackson-databind", version.ref = "jackson" }
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var java = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("Java", java.Name);
        Assert.Contains("Java 17", java.Runtimes);
        Assert.Contains("Java 21", java.Runtimes);
        Assert.Contains("Scala 2.13.12", java.Runtimes);
        Assert.Contains("Spring Boot", java.Frameworks);
        Assert.Contains("Quarkus", java.Frameworks);
        Assert.Contains("JUnit", java.TestFrameworks);
        Assert.Contains("TestNG", java.TestFrameworks);
        Assert.Contains("org.junit.jupiter:junit-jupiter", java.NotablePackages);
        Assert.Contains("org.testng:testng", java.NotablePackages);
        Assert.Contains("com.fasterxml.jackson.core:jackson-databind", java.NotablePackages);
        Assert.Contains("pom.xml", java.ManifestPaths);
        Assert.Contains("services/api/build.gradle", java.ManifestPaths);
        Assert.Contains("services/api/gradle/libs.versions.toml", java.ManifestPaths);
    }

    /// <summary>
    ///     Asynchronously detects C and C++ build and dependency facts from supported manifests.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsCppBuildAndDependencyManifests()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed cpp manifests", [
            ("CMakeLists.txt", """
cmake_minimum_required(VERSION 3.25)
project(native LANGUAGES C CXX)
set(CMAKE_C_STANDARD 17)
set(CMAKE_CXX_STANDARD 20)
find_package(fmt REQUIRED)
find_package(Catch2 CONFIG REQUIRED)
include(FetchContent)
FetchContent_Declare(spdlog URL https://example.invalid/spdlog)
enable_testing()
"""),
            ("meson.build", "project('native-meson', 'cpp')\ncheck_dep = dependency('check')\n"),
            ("vcpkg.json", "{ \"dependencies\": [\"zlib\", \"unity\"] }"),
            ("conanfile.txt", "[requires]\nboost/1.84.0\n"),
            ("conanfile.py", "requires = \"gtest/1.14.0\"\n"),
            ("Makefile", "all:\n\t$(CXX) main.cpp -o app\n"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var cpp = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("C / C++", cpp.Name);
        Assert.Contains("C", cpp.Runtimes);
        Assert.Contains("C++", cpp.Runtimes);
        Assert.Contains("C 17", cpp.Runtimes);
        Assert.Contains("C++ 20", cpp.Runtimes);
        Assert.Contains("CTest", cpp.TestFrameworks);
        Assert.Contains("GoogleTest", cpp.TestFrameworks);
        Assert.Contains("Catch2", cpp.TestFrameworks);
        Assert.Contains("Unity", cpp.TestFrameworks);
        Assert.Contains("Check", cpp.TestFrameworks);
        Assert.Contains("check", cpp.NotablePackages);
        Assert.Contains("fmt", cpp.NotablePackages);
        Assert.Contains("spdlog", cpp.NotablePackages);
        Assert.Contains("zlib", cpp.NotablePackages);
        Assert.Contains("boost", cpp.NotablePackages);
        Assert.Contains("gtest", cpp.NotablePackages);
        Assert.Contains("CMakeLists.txt", cpp.ManifestPaths);
        Assert.Contains("meson.build", cpp.ManifestPaths);
        Assert.Contains("vcpkg.json", cpp.ManifestPaths);
        Assert.Contains("conanfile.txt", cpp.ManifestPaths);
        Assert.Contains("conanfile.py", cpp.ManifestPaths);
        Assert.Contains("Makefile", cpp.ManifestPaths);
    }

    /// <summary>
    ///     Asynchronously ignores vcpkg dependencies with non-string names while retaining valid dependencies.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_IgnoresNonStringVcpkgDependencyNames()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed invalid vcpkg dependency", [
            ("vcpkg.json", """
{
  "dependencies": [
    { "name": 42 },
    { "name": "zlib" }
  ]
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var cpp = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("zlib", Assert.Single(cpp.NotablePackages));
    }

    /// <summary>
    ///     Asynchronously detects Composer PHP runtime, framework, and testing dependencies.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsPhpComposerDependencies()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed composer manifest", [
            ("composer.json", """
{
  "require": { "php": "^8.3", "laravel/framework": "^11.0", "symfony/console": "^7.0" },
  "require-dev": { "phpunit/phpunit": "^11.0", "pestphp/pest": "^2.0" }
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var php = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("PHP", php.Name);
        Assert.Contains("PHP 8.3", php.Runtimes);
        Assert.Contains("Laravel", php.Frameworks);
        Assert.Contains("Symfony", php.Frameworks);
        Assert.Contains("PHPUnit", php.TestFrameworks);
        Assert.Contains("Pest", php.TestFrameworks);
        Assert.Contains("laravel/framework", php.NotablePackages);
        Assert.Contains("symfony/console", php.NotablePackages);
        Assert.Contains("phpunit/phpunit", php.NotablePackages);
        Assert.Contains("pestphp/pest", php.NotablePackages);
        Assert.Contains("composer.json", php.ManifestPaths);
    }

    /// <summary>
    ///     Asynchronously detects Ruby facts declared in a Gemfile and gemspec.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsRubyBundlerAndGemspecDependencies()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed ruby manifests", [
            ("Gemfile", """
ruby "3.3.0"
gem "rails"
gem "sinatra"
gem "hanami"
gem "rspec-rails"
gem "minitest"
"""),
            ("example.gemspec", """
Gem::Specification.new do |spec|
  spec.required_ruby_version = ">= 3.2"
  spec.add_dependency "hanami-router"
end
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var ruby = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("Ruby", ruby.Name);
        Assert.Contains("Ruby 3.3.0", ruby.Runtimes);
        Assert.Contains("Ruby 3.2", ruby.Runtimes);
        Assert.Contains("Rails", ruby.Frameworks);
        Assert.Contains("Sinatra", ruby.Frameworks);
        Assert.Contains("Hanami", ruby.Frameworks);
        Assert.Contains("RSpec", ruby.TestFrameworks);
        Assert.Contains("Minitest", ruby.TestFrameworks);
        Assert.Contains("hanami-router", ruby.NotablePackages);
        Assert.Contains("Gemfile", ruby.ManifestPaths);
        Assert.Contains("example.gemspec", ruby.ManifestPaths);
    }

    /// <summary>
    ///     Asynchronously detects Scala facts and test frameworks declared by sbt.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsScalaSbtDependencies()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed sbt manifest", [
            ("build.sbt", """
scalaVersion := "2.13.14"
libraryDependencies ++= Seq(
  "com.typesafe.akka" %% "akka-actor" % "2.8.5",
  "org.typelevel" %% "cats-effect" % "3.5.4",
  "org.scalatest" %% "scalatest" % "3.2.18" % Test,
  "org.scalameta" %% "munit" % "1.0.0" % Test
)
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var scala = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("Scala", scala.Name);
        Assert.Contains("Scala 2.13.14", scala.Runtimes);
        Assert.Contains("Akka", scala.Frameworks);
        Assert.Contains("Cats Effect", scala.Frameworks);
        Assert.Contains("ScalaTest", scala.TestFrameworks);
        Assert.Contains("MUnit", scala.TestFrameworks);
        Assert.Contains("com.typesafe.akka:akka-actor", scala.NotablePackages);
        Assert.Contains("build.sbt", scala.ManifestPaths);
    }

    /// <summary>
    ///     Asynchronously reports Bats when a repository contains a Bats test file.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_ReportsBatsFromShellTestFile()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed bats file", [
            ("scripts/check.bats", "@test \"works\" { [ 1 -eq 1 ]; }\n"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var shell = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("Shell", shell.Name);
        Assert.Equal(["Bats"], shell.TestFrameworks);
        Assert.Empty(shell.ManifestPaths);
    }

    /// <summary>Detects Kotlin versions, Android modules, and test dependencies from Gradle.</summary>
    /// <param name="kotlinPlugin">The Kotlin plugin declaration.</param>
    /// <param name="kotlinDependency">The Kotlin standard library declaration.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData("id(\"org.jetbrains.kotlin.android\") version \"2.1.0\"", "")]
    [InlineData("kotlin(\"android\") version \"2.1.0\"", "")]
    [InlineData("", "implementation(\"org.jetbrains.kotlin:kotlin-stdlib:2.1.0\")")]
    public async Task AnalyzeAsync_DetectsKotlinGradleAndAndroid(string kotlinPlugin, string kotlinDependency)
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed Kotlin Android Gradle project", [
            ("app/build.gradle.kts", $$"""
                plugins {
                    id("com.android.application") version "8.7.0"
                    {{kotlinPlugin}}
                }
                dependencies {
                    {{kotlinDependency}}
                    testImplementation("org.junit.jupiter:junit-jupiter:5.11.0")
                    testImplementation("io.kotest:kotest-runner-junit5:5.9.1")
                }
                """),
            ("settings.gradle.kts", "rootProject.name = \"billing\"\ninclude(\":app\")\n"),
            ("gradle/libs.versions.toml", "[libraries]\ncommons-io = { module = \"commons-io:commons-io\", version = \"2.18.0\" }\n"),
            ("pom.xml", "<project><properties><maven.compiler.release>21</maven.compiler.release></properties></project>"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        Assert.Equal(2, profile.EcosystemCount);
        var kotlin = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == "Kotlin");
        Assert.Equal(["Kotlin 2.1.0"], kotlin.Runtimes);
        Assert.Contains("Android", kotlin.Frameworks);
        Assert.Equal(["JUnit", "Kotest"], kotlin.TestFrameworks);
        Assert.Equal(["app/build.gradle.kts", "gradle/libs.versions.toml", "settings.gradle.kts"], kotlin.ManifestPaths);
        Assert.Contains("commons-io:commons-io", kotlin.NotablePackages);
        Assert.Contains("Kotlin 2.1.0", profile.StackSummary);
        Assert.Contains("Android", profile.StackSummary);
        Assert.Contains("JUnit", profile.StackSummary);
        Assert.Contains("Kotest", profile.StackSummary);
        var java = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == "Java");
        Assert.Equal(["Java 21"], java.Runtimes);
        Assert.Equal(["pom.xml"], java.ManifestPaths);
    }

    /// <summary>Keeps a nested Java Gradle build separate from a root Kotlin Gradle build.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_KeepsNestedJavaGradleBuildSeparateFromRootKotlinBuild()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed independent Gradle builds", [
            ("settings.gradle.kts", "rootProject.name = \"billing\"\ninclude(\":app\")\n"),
            ("build.gradle.kts", "allprojects {}\njava { sourceCompatibility = JavaVersion.VERSION_21 }\n"),
            ("app/build.gradle.kts", "plugins { id(\"org.jetbrains.kotlin.jvm\") version \"2.1.0\" }\n"),
            ("tools/settings.gradle", "rootProject.name = 'tools'\n"),
            ("tools/build.gradle", "plugins { id 'java' }\n"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var kotlin = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == "Kotlin");
        Assert.Equal(["Java 21", "Kotlin 2.1.0"], kotlin.Runtimes);
        Assert.Equal(["app/build.gradle.kts", "build.gradle.kts", "settings.gradle.kts"], kotlin.ManifestPaths);
        Assert.Contains("Kotlin 2.1.0", profile.StackSummary);
        var java = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == "Java");
        Assert.Equal(["tools/build.gradle", "tools/settings.gradle"], java.ManifestPaths);
    }

    /// <summary>Reads F# project facts and names the shared ecosystem according to the project types.</summary>
    /// <param name="hasCSharpProject">Whether the repository also contains a C# project.</param>
    /// <param name="ecosystemName">The expected ecosystem display name.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(false, "F# (.NET)")]
    [InlineData(true, "C# / F# (.NET)")]
    public async Task AnalyzeAsync_DetectsFSharpProjectsAndExpecto(bool hasCSharpProject, string ecosystemName)
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed F# project", [
            ("Payment.Tests/Payment.Tests.fsproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net9.0</TargetFramework></PropertyGroup>
                  <ItemGroup><PackageReference Include="Expecto" Version="10.2.3" /></ItemGroup>
                </Project>
                """),
        ]);
        if (hasCSharpProject)
        {
            head = StructuralSnapshotFixture.CommitFiles(repository, "add C# project", [
                ("Cli/Cli.csproj", "<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>"),
            ]);
        }

        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var dotnet = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal(ecosystemName, dotnet.Name);
        Assert.Equal(hasCSharpProject ? ["net10.0", "net9.0"] : ["net9.0"], dotnet.Runtimes);
        Assert.Equal(["Expecto"], dotnet.TestFrameworks);
        Assert.Contains("Expecto", dotnet.NotablePackages);
        Assert.Equal(hasCSharpProject ? ["Cli/Cli.csproj", "Payment.Tests/Payment.Tests.fsproj"] : ["Payment.Tests/Payment.Tests.fsproj"],
            dotnet.ManifestPaths);
    }

    /// <summary>Reads literal PowerShell version and module dependencies from a module manifest.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsPowerShellModuleManifestAndPester()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed PowerShell module manifest", [
            ("Deploy.psd1", """
                @{
                    RootModule = 'Deploy.psm1'
                    PowerShellVersion = '7.4'
                    RequiredModules = @(
                        'Pester',
                        @{ ModuleName = 'PSReadLine'; ModuleVersion = '2.3.6' }
                    )
                    PrivateData = @{ ModuleName = 'Unrelated' }
                }
                """),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var powershell = Assert.Single(profile.Ecosystems);
        Assert.Equal("PowerShell", powershell.Name);
        Assert.Equal(["7.4"], powershell.Runtimes);
        Assert.Equal(["Pester"], powershell.TestFrameworks);
        Assert.Equivalent(new[] { "Deploy.psm1", "Pester", "PSReadLine" }, powershell.NotablePackages, strict: true);
        Assert.Equal(["Deploy.psd1"], powershell.ManifestPaths);
        Assert.Contains("PowerShell 7.4", profile.StackSummary);
        Assert.Contains("Pester", profile.StackSummary);
    }

    /// <summary>Detects Pester from a test script in a repository without a module manifest.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_ReportsPesterFromPowerShellTestFile()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed Pester script", [
            ("tests/Deploy.Tests.ps1", "Describe 'deploy' { It 'starts' { Invoke-Deploy } }"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var powershell = Assert.Single(profile.Ecosystems);
        Assert.Equal("PowerShell", powershell.Name);
        Assert.Equal(["Pester"], powershell.TestFrameworks);
        Assert.Empty(powershell.ManifestPaths);
        Assert.Contains("PowerShell", profile.StackSummary);
        Assert.Contains("Pester", profile.StackSummary);
    }

    /// <summary>Discovers Dockerfile variants and caps distinct literal base images across the repository.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsDockerStagesAndCapsBaseImages()
    {
        using var repository = new TemporaryGitRepository();
        var images = Enumerable.Range(0, 13).Select(index => $"base{index:D2}:1").ToArray();
        var extraStages = string.Join('\n', images.Reverse().Select(image => $"FROM {image}"));
        var digest = new string('a', 64);
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed container build files", [
            ("Dockerfile", $$"""
                ARG BASE=use-default:1
                FROM ${BASE} AS builder
                FROM builder AS package
                FROM --platform=linux/arm64 alpine:3.20@sha256:{{digest}} AS tools
                """),
            ("docker/Dockerfile.tools", "FROM alpine:3.20"),
            ("docker/ci.Dockerfile", extraStages),
            ("Containerfile", "FROM alpine:3.20 AS runtime"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var docker = Assert.Single(profile.Ecosystems);
        Assert.Equal("Docker", docker.Name);
        Assert.Equal(["${BASE}", "alpine:3.20", ..images.Take(10)], docker.Runtimes);
        Assert.Equal(["builder", "package", "runtime", "tools"], docker.NotablePackages);
        Assert.Equivalent(new[] { "Containerfile", "docker/ci.Dockerfile", "docker/Dockerfile.tools", "Dockerfile" },
            docker.ManifestPaths, strict: true);
        Assert.Contains("Docker", profile.StackSummary);
        Assert.Contains("${BASE}", profile.StackSummary);
    }

    /// <summary>
    ///     Asynchronously detects JavaScript framework dependencies from package.json.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_DetectsJavaScriptComponentFrameworks()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed component frameworks", [
            ("package.json", """
{
  "dependencies": { "vue": "^3.4.0", "svelte": "^4.0.0", "astro": "^4.0.0", "nuxt": "^3.0.0" }
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var node = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal(RepositoryProfileConstants.NodeEcosystemName, node.Name);
        Assert.Contains("Vue", node.Frameworks);
        Assert.Contains("Svelte", node.Frameworks);
        Assert.Contains("Astro", node.Frameworks);
        Assert.Contains("Nuxt", node.Frameworks);
        Assert.Contains("vue", node.NotablePackages);
        Assert.Contains("svelte", node.NotablePackages);
        Assert.Contains("astro", node.NotablePackages);
        Assert.Contains("nuxt", node.NotablePackages);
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

    /// <summary>Asynchronously probes changed CloudFormation candidates and the twenty nearest unchanged candidates.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_ProbesCloudFormationCandidatesByDistanceThenPath()
    {
        const string changedPath = "zz/changed.json";
        const string nearbyPath = "infra/api/19-template.yaml";
        const string beyondLimitPath = "infra/api/20-template.yaml";
        const string distantPath = "aaa/template.yaml";
        const string template = "Resources:\n  Bucket:\n    Type: AWS::S3::Bucket\n";
        using var repository = new TemporaryGitRepository();
        var files = Enumerable.Range(0, 19)
            .Select(index => ($"infra/api/{index:D2}-settings.yaml", "settings: unrelated\n"))
            .ToList();
        files.AddRange([(nearbyPath, template), (beyondLimitPath, template), (distantPath, template)]);
        var mergeBase = StructuralSnapshotFixture.CommitFiles(repository, "add infrastructure candidates", files);
        var head = StructuralSnapshotFixture.CommitFiles(repository, "add source and remote template", [
            ("infra/api/Source.cs", "public class Source {}\n"),
            (changedPath, """{"Resources":{"Queue":{"Type":"AWS::SQS::Queue"}}}"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, mergeBase, head, [
            StructuralSnapshotFixture.Added(repository, head, "infra/api/Source.cs"),
            StructuralSnapshotFixture.Added(repository, head, changedPath),
        ]);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(repository.RootPath, snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var cloudFormation = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == "AWS CloudFormation");
        Assert.Equal([nearbyPath, changedPath], cloudFormation.ManifestPaths.Order(StringComparer.Ordinal));
        Assert.Equal(["AWS::S3::Bucket", "AWS::SQS::Queue"], cloudFormation.NotablePackages.Order(StringComparer.Ordinal));
    }

    /// <summary>Asynchronously caps CloudFormation manifests and distinct resource types.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_CapsCloudFormationManifestsAndDistinctResourceTypes()
    {
        using var repository = new TemporaryGitRepository();
        var files = Enumerable.Range(0, 25).Select(index => (Path: $"infra/{index:D2}.template", Content: $"""
            Resources:
              Bucket:
                Type: AWS::S3::Bucket
              Extension:
                Type: AWS::Example::Resource{index:D2}
            """)).ToArray();
        var mergeBase = repository.Revision;
        var head = StructuralSnapshotFixture.CommitFiles(repository, "add many CloudFormation templates", files);
        var entries = files.Select(file => StructuralSnapshotFixture.Added(repository, head, file.Path)).ToArray();
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, mergeBase, head, entries);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(repository.RootPath, snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var cloudFormation = Assert.Single(profile.Ecosystems, ecosystem => ecosystem.Name == "AWS CloudFormation");
        Assert.Equal(20, cloudFormation.ManifestPaths.Count);
        Assert.Equal(12, cloudFormation.NotablePackages.Count);
        Assert.Equal(12, cloudFormation.NotablePackages.Distinct(StringComparer.Ordinal).Count());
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
    ///     Asynchronously skips an unresolved MSBuild property in a target framework list while keeping the literal values.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_SkipsUnresolvedMsBuildPropertyInTargetFrameworks()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed unresolved target frameworks", [
            ("app/App.csproj", """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFrameworks>$(TargetFrameworks);net10.0-ios</TargetFrameworks></PropertyGroup>
</Project>
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var dotnet = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal(["net10.0-ios"], dotnet.Runtimes);
        Assert.Contains("app/App.csproj", dotnet.ManifestPaths);
    }

    /// <summary>
    ///     Asynchronously reports no runtime when a single target framework is an unresolved MSBuild property.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task AnalyzeAsync_SkipsUnresolvedMsBuildPropertyInTargetFramework()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed unresolved target framework", [
            ("app/App.csproj", """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>$(DefaultTargetFramework)</TargetFramework></PropertyGroup>
</Project>
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var dotnet = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Empty(dotnet.Runtimes);
        Assert.Contains("app/App.csproj", dotnet.ManifestPaths);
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

    [Fact]
    /// <summary>Skips malformed and over-limit YAML/JSON manifests while parsing supported CloudFormation tags.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task AnalyzeAsync_SkipsMalformedStructuredDocumentsAndReadsCloudFormationTags()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed safe manifest parsing", [
            ("openapi/broken.openapi.yaml", "openapi: [\n"),
            ("openapi/broken.openapi.json", "{\"openapi\": [}"),
            ("openapi/wrong.openapi.yaml", "info:\n  title: Missing version\n"),
            ("infra/stack.yaml", "Resources:\n  Bucket:\n    Type: AWS::S3::Bucket\n    Properties:\n      Name: !Sub '${Prefix}-bucket'\n      Ref: !Ref BucketName\n      Arn: !GetAtt Bucket.Arn\n"),
            ("openapi/alias.openapi.yaml", "openapi: 3.1.0\ninfo: &details\n  title: Alias API\n  version: 1.0\ncopy: *details\n"),
            ("openapi/large.openapi.yaml", "openapi: 3.1.0\ninfo:\n  title: Large API\n  version: 1.0\nitems:\n" +
                string.Concat(Enumerable.Repeat("  - x\n", 10_010))),
            ("openapi/amplified.openapi.yaml", BuildAmplifiedYaml()),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var logger = new RecordingLogger<RepositoryProfileService>();
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory(), logger);

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var openApi = Assert.Single(profile.Ecosystems, item => item.Name == "OpenAPI");
        Assert.Equal(["openapi/alias.openapi.yaml"], openApi.ManifestPaths);
        Assert.Contains(logger.Entries, entry => entry.Message.Contains("openapi/large.openapi.yaml", StringComparison.Ordinal)
            && entry.Message.Contains("manifests.node_limit_exceeded", StringComparison.Ordinal));
        Assert.Contains(logger.Entries, entry => entry.Message.Contains("openapi/amplified.openapi.yaml", StringComparison.Ordinal)
            && entry.Message.Contains("manifests.node_limit_exceeded", StringComparison.Ordinal));
        Assert.Contains(logger.Entries, entry => entry.Message.Contains("openapi/broken.openapi.yaml", StringComparison.Ordinal)
            && entry.Message.Contains("manifests.invalid_document", StringComparison.Ordinal));
        Assert.Contains(logger.Entries, entry => entry.Message.Contains("openapi/broken.openapi.json", StringComparison.Ordinal)
            && entry.Message.Contains("manifests.invalid_document", StringComparison.Ordinal));
        var cloudFormation = Assert.Single(profile.Ecosystems, item => item.Name == "AWS CloudFormation");
        Assert.Contains("AWS::S3::Bucket", cloudFormation.NotablePackages);
        Assert.Contains("infra/stack.yaml", cloudFormation.ManifestPaths);
    }

    /// <summary>Detects the declared facts for each structured ecosystem manifest.</summary>
    /// <param name="ecosystemName">The ecosystem under test.</param>
    /// <param name="manifestPath">The repository-relative manifest path.</param>
    /// <param name="content">The exact manifest contents.</param>
    /// <param name="expectedRuntimes">The exact runtime facts.</param>
    /// <param name="expectedPackages">The exact notable package facts.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [MemberData(nameof(StructuredManifestRows))]
    public async Task AnalyzeAsync_CollectsStructuredEcosystemFacts(
        string ecosystemName, string manifestPath, string content, string[] expectedRuntimes, string[] expectedPackages)
    {
        using var repository = new TemporaryGitRepository();
        var mergeBase = repository.Revision;
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed structured manifest", [(manifestPath, content)]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, mergeBase, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var ecosystem = Assert.Single(profile.Ecosystems);
        Assert.Equal(ecosystemName, ecosystem.Name);
        Assert.Equal(expectedRuntimes.Order(StringComparer.Ordinal), ecosystem.Runtimes.Order(StringComparer.Ordinal));
        Assert.Equal([manifestPath], ecosystem.ManifestPaths);
        Assert.Empty(ecosystem.Frameworks);
        Assert.Empty(ecosystem.TestFrameworks);
        Assert.Equal(expectedPackages.Order(StringComparer.Ordinal), ecosystem.NotablePackages.Order(StringComparer.Ordinal));
        Assert.Empty(profile.Markers);
    }

    [Fact]
    /// <summary>Detects Node workspace tools and Bazel workspace roots.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task AnalyzeAsync_DetectsWorkspaceToolsAndBazelRoots()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed workspace manifests", [
            ("pnpm-workspace.yaml", "packages:\n  - 'apps/*'\n"),
            ("package.json", "{\"packageManager\":\"pnpm@9.0.0\",\"workspaces\":{\"packages\":[\"apps/*\"]}}"),
            ("lerna.json", "{\"packages\":[\"packages/*\"]}"),
            ("nx.json", "{}"),
            ("turbo.json", "{}"),
            ("MODULE.bazel", "module(name = \"sample_root\", version = \"1.0\")\n"),
            ("apps/npm/package.json", "{\"workspaces\":[\"packages/*\"]}"),
            ("apps/yarn/package.json", "{\"workspaces\":{\"packages\":[\"packages/*\"]}}"),
            ("apps/yarn/yarn.lock", "# frozen lockfile\n"),
            ("apps/web/package.json", "{\"name\":\"web\",\"dependencies\":{\"react\":\"18\"}}"),
            ("apps/web/src/app.ts", "export const app = true;\n"),
            ("packages/core/BUILD.bazel", "# package marker\n"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var profile = Assert.IsType<RepositoryStackProfile>(result.Data);
        var node = Assert.Single(profile.Ecosystems, item => item.Name == "TypeScript / JavaScript");
        Assert.Contains("pnpm workspaces", node.Frameworks);
        Assert.Contains("npm workspaces", node.Frameworks);
        Assert.Contains("Yarn workspaces", node.Frameworks);
        Assert.Contains("Lerna", node.Frameworks);
        Assert.Contains("Nx", node.Frameworks);
        Assert.Contains("Turborepo", node.Frameworks);
        Assert.Contains("pnpm-workspace.yaml", node.ManifestPaths);
        Assert.Contains("package.json", node.ManifestPaths);
        var bazel = Assert.Single(profile.Ecosystems, item => item.Name == "Bazel");
        Assert.Contains("sample_root", bazel.NotablePackages);
        Assert.Contains("MODULE.bazel", bazel.ManifestPaths);
        Assert.Contains("packages/core/BUILD.bazel", bazel.ManifestPaths);
    }

    [Fact]
    /// <summary>Reports Make as a standalone ecosystem when no C/C++ manifests are present.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task AnalyzeAsync_ReportsMakeAsStandaloneEcosystemWithoutCppManifests()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed standalone Make", [
            ("Makefile", "build:\n\techo build\n"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var make = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("Make", make.Name);
        Assert.Contains("Makefile", make.ManifestPaths);
    }

    [Fact]
    /// <summary>Reports Just recipes from a Justfile.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task AnalyzeAsync_ReportsJustRecipes()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed Just", [
            ("Justfile", "build:\n    echo build\n"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, []);
        var service = StructuralServiceFactory.CreateProfileService(StructuralServiceFactory.CreateReaderFactory());

        var result = await service.AnalyzeAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var just = Assert.Single(Assert.IsType<RepositoryStackProfile>(result.Data).Ecosystems);
        Assert.Equal("Just", just.Name);
        Assert.Contains("Justfile", just.ManifestPaths);
    }

    private static string BuildAmplifiedYaml()
    {
        var builder = new System.Text.StringBuilder("openapi: 3.1.0\ninfo:\n  title: Amplified API\n  version: 1.0\nbase: &base\n");
        for (var index = 0; index < 120; index++)
        {
            builder.Append("  - value").Append(index).Append('\n');
        }

        builder.Append("copies:\n");
        for (var index = 0; index < 100; index++)
        {
            builder.Append("  - *base\n");
        }

        return builder.ToString();
    }
}
