using System.Text.Json;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Engine.IntegrationTests.Analysis.Pipeline.Support;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using ChangeLens.Infrastructure.LocalState.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.Analysis.Pipeline;

/// <summary>
///     Verifies the six-stage structural pipeline over real temporary Git repositories, including the published
///     structural section and its facts.
/// </summary>
public sealed class StructuralPipelineTests
{
    private static readonly string[] ExpectedStages =
    [
        "capturing",
        "understandingRepository",
        "collectingEvidence",
        "connectingEvidence",
        "assemblingStory",
        "validatingAndPublishing",
    ];

    /// <summary>Asynchronously verifies a polyglot change passes all six stages and publishes structural evidence.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PolyglotChangePassesSixStagesAndPublishesStructuralEvidence()
    {
        using var repository = CreatePolyglotRepository(includeUnsupportedChange: false);
        var client = new ScriptedModelCompletionClient(ScriptedReplies.Curator);
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(60));

        var result = terminal.RootElement.GetProperty("result");
        Assert.True(
            result.GetProperty("state").GetString() is "completed" or "completedWithLimitations",
            $"The polyglot run reached unexpected state '{result.GetProperty("state").GetString()}'.");
        Assert.Equal(ExpectedStages, await ReadStagesAsync(host, runId));
        Assert.Contains(
            result.GetProperty("facts").EnumerateArray(),
            fact => fact.GetProperty("kind").GetString() == "repositoryStackDetected");
        Assert.Contains(
            result.GetProperty("facts").EnumerateArray(),
            fact => fact.GetProperty("kind").GetString() == "changedSymbolsExtracted");
        Assert.Contains(
            result.GetProperty("facts").EnumerateArray(),
            fact => fact.GetProperty("kind").GetString() == "relatedTestsLinked");

        var structural = result.GetProperty("readingModel").GetProperty("structural");
        Assert.Equal("analyzed", structural.GetProperty("status").GetString());
        Assert.Equal(0, structural.GetProperty("unsupportedChangedFileCount").GetInt32());
        var ecosystems = structural.GetProperty("repositoryProfile").GetProperty("ecosystems").EnumerateArray().ToArray();
        Assert.Contains(ecosystems, ecosystem => ecosystem.GetProperty("name").GetString() == "C# (.NET)");
        Assert.Contains(ecosystems, ecosystem => ecosystem.GetProperty("name").GetString() == "TypeScript / JavaScript");
        var citationSymbols = structural.GetProperty("citationSymbols").EnumerateArray().ToArray();
        Assert.NotEmpty(citationSymbols);
        var relatedFiles = structural.GetProperty("relatedTests").GetProperty("files").EnumerateArray().ToArray();
        Assert.NotEmpty(relatedFiles);
        Assert.Contains(
            relatedFiles,
            file => file.GetProperty("path").GetString() == "tests/PaymentClientTests.cs"
                && file.GetProperty("language").GetString() == "csharp"
                && file.GetProperty("testFramework").GetString() == "xUnit"
                && file.GetProperty("areaIds").EnumerateArray().Any(area => area.GetString() == "t1"));
        Assert.Contains(relatedFiles, file => file.GetProperty("path").GetString() == "src/ui/payment.test.ts");
        Assert.Contains(
            result.GetProperty("readingModel").GetProperty("assurances").EnumerateArray(),
            assurance => assurance.GetProperty("kind").GetString() == "testsNotExecuted");

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies a change with one supported and one unsupported file reports partial coverage.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task MixedLanguagesChangeReportsPartialLanguages()
    {
        using var repository = CreatePolyglotRepository(includeUnsupportedChange: true);
        var client = new ScriptedModelCompletionClient(ScriptedReplies.Curator);
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(60));

        var structural = terminal.RootElement.GetProperty("result").GetProperty("readingModel").GetProperty("structural");
        Assert.Equal("partialLanguages", structural.GetProperty("status").GetString());
        Assert.Equal(1, structural.GetProperty("unsupportedChangedFileCount").GetInt32());

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies an unsupported-only change reports no supported languages.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task UnsupportedOnlyChangeReportsNoSupportedLanguages()
    {
        var repository = TemporaryGitRepository.CreateUnborn();
        using var disposable = repository;
        repository.CommitFileToTarget("docs/readme.md", $"# Readme\n\noriginal\n");
        repository.CommitFileAtHead("docs/readme.md", $"# Readme\n\n{PipelineRepositories.CommittedMarker}\n");
        var client = new ScriptedModelCompletionClient(ScriptedReplies.Curator);
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(60));

        var structural = terminal.RootElement.GetProperty("result").GetProperty("readingModel").GetProperty("structural");
        Assert.Equal("noSupportedLanguages", structural.GetProperty("status").GetString());
        Assert.Equal(1, structural.GetProperty("unsupportedChangedFileCount").GetInt32());
        Assert.Empty(structural.GetProperty("citationSymbols").EnumerateArray());
        Assert.Empty(structural.GetProperty("repositoryProfile").GetProperty("ecosystems").EnumerateArray());

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asynchronously verifies a changed file on an excluded path is left out of the changed-symbol fact.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ChangedSymbolFactLeavesOutExcludedPaths()
    {
        using var repository = TemporaryGitRepository.CreateUnborn();
        repository.CommitFileToTarget("src/total.ts", "export function total(): number {\n  return 1;\n}\n");
        repository.CommitFileAtHead("src/total.ts", "export function total(): number {\n  return 2;\n}\n");
        repository.CommitFileAtHead("src/credentials.ts", "export function credentials(): number {\n  return 3;\n}\n");
        var client = new ScriptedModelCompletionClient(ScriptedReplies.Curator);
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services => services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client)),
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TimeSpan.FromSeconds(60));

        var fact = Assert.Single(
            terminal.RootElement.GetProperty("result").GetProperty("facts").EnumerateArray(),
            candidate => candidate.GetProperty("kind").GetString() == "changedSymbolsExtracted");
        Assert.Equal(1, fact.GetProperty("count").GetInt32());
        Assert.StartsWith("1 file ", fact.GetProperty("detail").GetString(), StringComparison.Ordinal);

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<IReadOnlyList<string>> ReadStagesAsync(AnalysisPipelineTestHost host, string runId)
    {
        await using var scope = host.Host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ChangeLensLocalStateDbContext>();
        return await context.Database.SqlQueryRaw<string>(
                "SELECT stage AS \"Value\" FROM analysis_run_steps WHERE run_id = {0} ORDER BY step_order",
                runId)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    private static TemporaryGitRepository CreatePolyglotRepository(bool includeUnsupportedChange)
    {
        var repository = TemporaryGitRepository.CreateUnborn();
        repository.CommitFileToTarget(
            "src/Api/Api.csproj",
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="xunit" Version="2.9.0" />
              </ItemGroup>
            </Project>
            """);
        repository.CommitFileToTarget(
            "src/ui/package.json",
            """{"name":"ui","dependencies":{"react":"18.3.1"},"devDependencies":{"typescript":"5.6.2","vitest":"2.1.0"}}""");
        repository.CommitFileToTarget("src/ui/tsconfig.json", """{"compilerOptions":{"strict":true}}""");
        repository.CommitFileToTarget(
            "src/Api/PaymentClient.cs",
            """
            namespace Example;

            public sealed class PaymentClient
            {
                public Task<PaymentResult> CreatePaymentAsync(Guid orderId)
                {
                    return Task.FromResult(PaymentResult.Ok);
                }
            }
            """);
        repository.CommitFileToTarget(
            "src/ui/payment.ts",
            """
            export async function createPayment(orderId: string): Promise<string> {
              return orderId;
            }
            """);
        repository.CommitFileToTarget(
            "tests/PaymentClientTests.cs",
            """
            using Xunit;

            public sealed class PaymentClientTests
            {
                [Fact]
                public void CreatePayment_RetriesOnce()
                {
                    var client = new PaymentClient();
                    client.CreatePaymentAsync(Guid.NewGuid());
                }
            }
            """);
        repository.CommitFileToTarget(
            "src/ui/payment.test.ts",
            """
            import { createPayment } from "./payment";

            test("createPayment retries", async () => {
              await createPayment("order-1");
            });
            """);
        repository.CommitFileAtHead(
            "src/Api/PaymentClient.cs",
            """
            namespace Example;

            public sealed class PaymentClient
            {
                public Task<PaymentResult> CreatePaymentAsync(Guid orderId)
                {
                    // committed-marker
                    return Task.FromResult(PaymentResult.Ok);
                }
            }
            """);
        repository.CommitFileAtHead(
            "src/ui/payment.ts",
            """
            export async function createPayment(orderId: string): Promise<string> {
              return orderId.trim();
            }
            """);
        if (includeUnsupportedChange)
        {
            repository.CommitFileAtHead("docs/architecture.md", "# Architecture\n\nUpdated notes.\n");
        }

        return repository;
    }
}
