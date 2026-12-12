using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Analysis.Symbols.Services;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.Symbols;

/// <summary>Verifies structured manifest declarations through frozen Git snapshots.</summary>
public sealed class ManifestSymbolIntegrationTests
{
    /// <summary>Asynchronously resolves OpenAPI YAML operations and schemas.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesOpenApiYamlOperationAndSchema()
    {
        const string path = "api/openapi.yaml";
        const string content = "openapi: 3.1.0\npaths:\n  /users/{id}:\n    get:\n      operationId: getUser\ncomponents:\n  schemas:\n    User:\n      type: object\n";

        await AssertManifestSymbolsAsync(path, content,
        [
            (5, "GET /users/{id}", "/users/{id}", SymbolKind.Function, 4, 5),
            (9, "User", null, SymbolKind.Type, 8, 9),
        ]);
    }

    /// <summary>Asynchronously resolves OpenAPI JSON operations and schemas.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesOpenApiJsonOperationAndSchema()
    {
        const string path = "api/openapi.json";
        const string content = """
            {
              "openapi": "3.1.0",
              "paths": {
                "/widgets": {
                  "post": {
                    "operationId": "createWidget"
                  }
                }
              },
              "components": {
                "schemas": {
                  "Widget": {
                    "type": "object"
                  }
                }
              }
            }
            """;

        await AssertManifestSymbolsAsync(path, content,
        [
            (6, "POST /widgets", "/widgets", SymbolKind.Function, 5, 7),
            (13, "Widget", null, SymbolKind.Type, 12, 14),
        ]);
    }

    /// <summary>Asynchronously resolves Swagger 2 operations and definitions.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesSwaggerTwoOperationAndDefinition()
    {
        const string path = "api/swagger.json";
        const string content = """
            {
              "swagger": "2.0",
              "paths": {
                "/pets": {
                  "get": {
                    "summary": "List pets"
                  }
                }
              },
              "definitions": {
                "Pet": {
                  "type": "object"
                }
              }
            }
            """;

        await AssertManifestSymbolsAsync(path, content,
        [
            (6, "GET /pets", "/pets", SymbolKind.Function, 5, 7),
            (12, "Pet", null, SymbolKind.Type, 11, 13),
        ]);
    }

    /// <summary>Asynchronously resolves CloudFormation YAML resources, parameters, and outputs.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesCloudFormationYamlResourcesParametersAndOutputs()
    {
        const string path = "stack.yaml";
        const string content = "AWSTemplateFormatVersion: '2010-09-09'\nResources:\n  Bucket:\n    Type: AWS::S3::Bucket\nParameters:\n  Region:\n    Type: String\nOutputs:\n  Endpoint:\n    Value: https://example.test\n";

        await AssertManifestSymbolsAsync(path, content,
        [
            (4, "Bucket", null, SymbolKind.Type, 3, 4),
            (7, "Region", null, SymbolKind.Constant, 6, 7),
            (10, "Endpoint", null, SymbolKind.Field, 9, 10),
        ]);
    }

    /// <summary>Asynchronously resolves a CloudFormation resource from JSON template syntax.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesCloudFormationJsonTemplateResource()
    {
        const string path = "infra/stack.template";
        const string content = """
            {
              "Resources": {
                "Queue": {
                  "Type": "AWS::SQS::Queue"
                }
              }
            }
            """;

        await AssertManifestSymbolsAsync(path, content,
        [
            (4, "Queue", null, SymbolKind.Type, 3, 5),
        ]);
    }

    /// <summary>Asynchronously resolves CloudFormation from brace-leading YAML template syntax.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesBraceLeadingYamlTemplateFallback()
    {
        await AssertManifestSymbolsAsync("infra/stack.template", "{Resources: {Bucket: {Type: AWS::S3::Bucket}}}",
        [
            (1, "Bucket", null, SymbolKind.Type, 1, 1),
        ]);
    }

    /// <summary>Asynchronously resolves Compose services.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesComposeServices()
    {
        await AssertManifestSymbolsAsync("docker-compose.yaml", "services:\n  api:\n    image: example/api\n  db:\n    image: postgres\n",
        [
            (3, "api", null, SymbolKind.Module, 2, 3),
            (5, "db", null, SymbolKind.Module, 4, 5),
        ]);
    }

    /// <summary>Asynchronously resolves GitHub Actions jobs and steps.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesGitHubActionsJobAndStep()
    {
        await AssertManifestSymbolsAsync(".github/workflows/ci.yml",
            "jobs:\n  build:\n    steps:\n      - name: Checkout\n        id: checkout\n        uses: actions/checkout@v4\n",
        [
            (3, "build", null, SymbolKind.Function, 2, 6),
            (5, "checkout", "build", SymbolKind.Method, 4, 6),
        ]);
    }

    /// <summary>Asynchronously applies the configured parse timeout to YAML manifests.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_HonorsConfiguredManifestParseTimeout()
    {
        var result = await StructuralServiceFactory.CreateExtractor(parseTimeout: TimeSpan.Zero).ExtractAsync(
            SymbolLanguageIds.Yaml, ".github/workflows/ci.yml", "jobs: {build: {}}", TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(SymbolErrorCode.ParseTimedOut, result.Errors[0].Code);
    }

    /// <summary>Asynchronously excludes GitLab CI specification, reserved, and hidden keys.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ExcludesGitLabSpecReservedAndHiddenKeys()
    {
        await AssertManifestSymbolsAsync(".gitlab-ci.yml",
            "spec:\n  inputs:\n    name:\n      default: sample\n---\nbuild:\n  script:\n    - echo build\n.hidden:\n  script: ignored\nimage: alpine\n",
        [
            (7, "build", null, SymbolKind.Function, 6, 8),
        ]);
    }

    /// <summary>Asynchronously resolves Azure Pipelines stages and jobs.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesAzurePipelineStagesAndJobs()
    {
        await AssertManifestSymbolsAsync("azure-pipelines.yml",
            "stages:\n  - stage: verify\n    jobs:\n      - job: build\n      - job: integration\n",
        [
            (3, "verify", null, SymbolKind.Module, 2, 5),
            (4, "build", "verify", SymbolKind.Function, 4, 4),
            (5, "integration", "verify", SymbolKind.Function, 5, 5),
        ]);
    }

    /// <summary>Asynchronously resolves Make recipes and excludes patterns and phony targets.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesMakeRecipeAndExcludesPatternAndPhonyTargets()
    {
        await AssertManifestSymbolsAsync("Makefile",
            "# build comment\n.PHONY: build\nbuild: input\n\tcc input -o app\n%.o: %.c\n\tcc -c $<\n",
        [
            (4, "build", null, SymbolKind.Function, 3, 4),
        ]);
    }

    /// <summary>Asynchronously resolves Just recipes.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesJustRecipe()
    {
        await AssertManifestSymbolsAsync("Justfile", "# build comment\nbuild: input\n    echo build\n",
        [
            (3, "build", null, SymbolKind.Function, 2, 3),
        ]);
    }

    private static async Task AssertManifestSymbolsAsync(
        string path,
        string content,
        (int CitationLine, string Name, string? Container, SymbolKind Kind, int StartLine, int EndLine)[] expectedSymbols)
    {
        using var repository = new TemporaryGitRepository();
        var mergeBase = repository.Revision;
        var head = StructuralSnapshotFixture.CommitFiles(repository, "add manifest symbol fixture", [(path, content)]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(
            repository, mergeBase, head, [StructuralSnapshotFixture.Added(repository, head, path)]);
        var service = StructuralServiceFactory.CreateIndexService(
            StructuralServiceFactory.CreateReaderFactory(),
            StructuralServiceFactory.CreateExtractor(parseTimeout: TimeSpan.FromSeconds(5)));

        foreach (var expected in expectedSymbols)
        {
            var result = await service.FindEnclosingAsync(
                repository.RootPath,
                snapshot,
                new SymbolCitation(path, SymbolSide.After, expected.CitationLine, expected.CitationLine),
                TestContext.Current.CancellationToken);

            Assert.True(result.IsSuccess);
            Assert.Null(result.Data!.Diagnostics.SkipReason);
            Assert.Equal(expectedSymbols.Length, result.Data.Diagnostics.VerifiedDeclarationCount);
            var symbol = Assert.IsType<DeclaredSymbol>(result.Data.Symbol);
            Assert.Equal(expected.Name, symbol.Name);
            Assert.Equal(expected.Container, symbol.ContainerName);
            Assert.Equal(expected.Kind, symbol.Kind);
            Assert.Equal(expected.StartLine, symbol.StartLine);
            Assert.Equal(expected.EndLine, symbol.EndLine);
        }
    }
}
