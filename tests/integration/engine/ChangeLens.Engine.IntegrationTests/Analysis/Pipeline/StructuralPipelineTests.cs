using System.Collections.Concurrent;
using System.Text.Json;
using ChangeLens.Core.Analysis.RelatedTests.Interfaces;
using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.RelatedTests.Services;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Analysis.Symbols.Services;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Engine.IntegrationTests.Analysis.Pipeline.Support;
using ChangeLens.Engine.IntegrationTests.Protocol.Support;
using ChangeLens.Infrastructure.Analysis.Symbols.Extensions;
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

    /// <summary>
    ///     The terminal-state budget these structural fixtures allow, sized so a cold-start JIT or a concurrent gate under
    ///     parallel test load cannot turn a semantic pipeline assertion into a timeout.
    /// </summary>
    private static readonly TimeSpan TerminalBudget = TimeSpan.FromSeconds(120);

    /// <summary>
    ///     The per-file parse budget these structural fixtures allow, so a cold-start JIT or a concurrent gate under
    ///     parallel test load cannot turn a semantic extraction assertion into a parse timeout. The production bound stays
    ///     tighter and its timeout behavior is asserted separately.
    /// </summary>
    private static readonly TimeSpan ParseBudget = TimeSpan.FromSeconds(5);

    /// <summary>Asynchronously verifies a polyglot change passes all six stages and publishes structural evidence.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PolyglotChangePassesSixStagesAndPublishesStructuralEvidence()
    {
        using var repository = CreatePolyglotRepository(includeUnsupportedChange: false);
        var client = new ScriptedModelCompletionClient(ScriptedReplies.Curator);
        await using var host = await AnalysisPipelineTestHost.CreateAsync(
            services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client));
                services.AddSymbolsInfrastructure(ParseBudget);
            },
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TerminalBudget);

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

    /// <summary>Asynchronously verifies symbol coverage and related-test limits in a polyglot pipeline run.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task PolyglotChangeKeepsSymbolExtractionAndRelatedTestDiscoveryBounded()
    {
        const string oversizePath = "dotnet/Oversize.cs";
        var pairs = CreatePolyglotSourceAndTestPairs();
        (string Path, string Content)[] additionalFiles =
        [
            ("web/Counter.vue", "<script lang=\"ts\">export function counter(): number { return 1; }</script>\n"),
            ("Dockerfile", "FROM alpine AS app\nRUN echo ready\n"),
            ("api/counter.proto", "syntax = \"proto3\";\nmessage Counter { int32 value = 1; }\n"),
            ("api/counter.graphql", "type Counter { value: Int! }\n"),
            ("api/openapi.yaml", "openapi: 3.1.0\npaths:\n  /counter:\n    get:\n      summary: Read the counter\n"),
            (".github/workflows/check.yml", "jobs:\n  check:\n    runs-on: ubuntu-latest\n"),
        ];
        var changedFiles = pairs.SelectMany(pair => new[] { pair.Source, pair.Test }).Concat(additionalFiles).ToArray();
        using var repository = new TemporaryGitRepository();
        for (var index = 0; index < 260; index++)
        {
            repository.WriteFile(
                $"dotnet/tests/Overflow{index:D3}Tests.cs",
                $"public class Overflow{index:D3}Tests {{ [Fact] public void Counts() {{ new Counter().CountItems(); }} }}\n");
        }

        CommitPolyglotFiles(repository, "add baseline test candidates");
        ProtocolTestGit.Run(["-C", repository.RootPath, "update-ref", repository.DefaultTarget, "HEAD"]);
        foreach (var (path, content) in changedFiles)
        {
            repository.WriteFile(path, content);
        }

        repository.WriteFile(oversizePath, "//" + new string('x', 69_997) + "\n");
        CommitPolyglotFiles(repository, "add polyglot change");

        var symbolDiagnostics = new ConcurrentDictionary<string, SymbolIndexDiagnostics>(StringComparer.Ordinal);
        var discoveries = new ConcurrentQueue<RelatedTestDiscovery>();
        var client = new ScriptedModelCompletionClient(ScriptedReplies.Curator);
        await using var host = await AnalysisPipelineTestHost.CreateAsync(services =>
        {
            services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client));
            services.AddSymbolsInfrastructure(ParseBudget);
            services.AddScoped<SymbolIndexService>();
            services.AddScoped<RelatedTestDiscoveryService>();
            services.AddScoped(provider => new StructuralPipelineObservations(
                provider.GetRequiredService<SymbolIndexService>(), provider.GetRequiredService<RelatedTestDiscoveryService>(),
                symbolDiagnostics, discoveries));
            services.Replace(ServiceDescriptor.Scoped<ISymbolIndexService>(
                provider => provider.GetRequiredService<StructuralPipelineObservations>()));
            services.Replace(ServiceDescriptor.Scoped<IRelatedTestDiscoveryService>(
                provider => provider.GetRequiredService<StructuralPipelineObservations>()));
        }, AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TerminalBudget);

        var result = terminal.RootElement.GetProperty("result");
        var state = result.GetProperty("state").GetString();
        Assert.True(state is "completed" or "completedWithLimitations", $"Unexpected run state '{state}'. {result.GetProperty("terminal")}");
        Assert.Equal(ExpectedStages, await ReadStagesAsync(host, runId, completedOnly: true));
        var reading = result.GetProperty("readingModel").GetProperty("structural").GetProperty("relatedTests");
        var discovery = Assert.Single(discoveries);
        Assert.True(discovery.Diagnostics.CandidateFileCount > 250);
        Assert.Equal(250, discovery.Diagnostics.CandidateFilesRead);
        Assert.True(discovery.Diagnostics.CandidateCapExceeded);
        Assert.True(reading.GetProperty("truncated").GetBoolean());
        Assert.Equal(40, reading.GetProperty("files").GetArrayLength());
        Assert.True(reading.GetProperty("totalLinkedFiles").GetInt32() > 40);
        Assert.Equal(discovery.TotalLinkedFiles, reading.GetProperty("totalLinkedFiles").GetInt32());
        Assert.Equal(discovery.TotalLinkedCases, reading.GetProperty("totalLinkedCases").GetInt32());
        foreach (var (source, test) in pairs)
        {
            var linkedTest = Assert.Single(discovery.Files, file => file.Path == test.Path);
            Assert.Contains(source.Path, linkedTest.LinkedChangedPaths);
        }

        Assert.All(changedFiles, file =>
        {
            Assert.True(symbolDiagnostics.TryGetValue(file.Path, out var diagnostics), $"No symbol diagnostics for {file.Path}.");
            Assert.True(diagnostics.VerifiedDeclarationCount > 0, $"No verified symbols for {file.Path}. Skip: {diagnostics.SkipReason}");
        });
        Assert.Equal(0, symbolDiagnostics[oversizePath].DeclarationsParsed);
        Assert.Equal("Skipped because the file exceeds the analysis size limit", symbolDiagnostics[oversizePath].SkipReason);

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
            services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client));
                services.AddSymbolsInfrastructure(ParseBudget);
            },
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TerminalBudget);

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
            services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client));
                services.AddSymbolsInfrastructure(ParseBudget);
            },
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TerminalBudget);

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
            services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IModelCompletionClient>(_ => client));
                services.AddSymbolsInfrastructure(ParseBudget);
            },
            AnalysisPipelineTestHost.ReviewDisabled);
        await host.StartAsync(TestContext.Current.CancellationToken);
        await host.OpenRepositoryAsync(repository.RootPath);
        var freshnessToken = await host.PrepareFreshnessTokenAsync(repository.RootPath, repository.DefaultTarget);
        var runId = await host.StartAsync(repository.RootPath, repository.DefaultTarget, freshnessToken);

        using var terminal = await host.PollUntilTerminalAsync(runId, TerminalBudget);

        var fact = Assert.Single(
            terminal.RootElement.GetProperty("result").GetProperty("facts").EnumerateArray(),
            candidate => candidate.GetProperty("kind").GetString() == "changedSymbolsExtracted");
        Assert.Equal(1, fact.GetProperty("count").GetInt32());
        Assert.StartsWith("1 file ", fact.GetProperty("detail").GetString(), StringComparison.Ordinal);

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<IReadOnlyList<string>> ReadStagesAsync(
        AnalysisPipelineTestHost host, string runId, bool completedOnly = false)
    {
        await using var scope = host.Host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ChangeLensLocalStateDbContext>();
        return await context.Database.SqlQueryRaw<string>(
                "SELECT stage AS \"Value\" FROM analysis_run_steps WHERE run_id = {0} "
                + "AND ({1} = 0 OR state IN ('succeeded','succeededWithLimitations')) ORDER BY step_order",
                runId, completedOnly)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    private static void CommitPolyglotFiles(TemporaryGitRepository repository, string message)
    {
        ProtocolTestGit.Run(["-C", repository.RootPath, "add", "-A"]);
        ProtocolTestGit.Run(["-C", repository.RootPath, "commit", "--quiet", "--no-gpg-sign", "-m", message]);
    }

    private static ((string Path, string Content) Source, (string Path, string Content) Test)[] CreatePolyglotSourceAndTestPairs() =>
    [
        (("dotnet/Counter.cs", $"public class Counter {{ public int CountItems() => 1; }} // {PipelineRepositories.CommittedMarker}\n"),
            ("dotnet/tests/CounterTests.cs", "public class CounterTests { [Fact] public void Counts() { new Counter().CountItems(); } }\n")),
        (("typescript/counter.ts", "export function countItems() { return 1; }\n"),
            ("typescript/counter.test.ts", """
                import { it } from 'vitest';
                import { countItems } from './counter';
                function checkCount() { return countItems(); }
                it('counts items', () => checkCount());
                """)),
        (("python/counter.py", "def count_items():\n    return 1\n"),
            ("python/test_counter.py", "from counter import count_items\n\ndef test_counts():\n    assert count_items() == 1\n")),
        (("go/counter.go", "package counter\n\nfunc CountItems() int { return 1 }\n"),
            ("go/counter_test.go", "package counter\n\nimport \"testing\"\n\nfunc TestCounts(t *testing.T) { CountItems() }\n")),
        (("rust/counter.rs", "pub fn count_items() -> u32 { 1 }\n"),
            ("rust/tests/counter.rs", "#[test]\nfn counts() { assert_eq!(count_items(), 1); }\n")),
        (("java/Counter.java", "public class Counter { public int countItems() { return 1; } }\n"),
            ("java/tests/CounterTest.java", """
                import org.junit.Test;
                class CounterTest { @Test public void counts() { new Counter().countItems(); } }
                """)),
        (("kotlin/Counter.kt", "class Counter { fun countItems() = 1 }\n"),
            ("kotlin/tests/CounterTest.kt", """
                import org.junit.jupiter.api.Test
                class CounterTest { @Test fun counts() { Counter().countItems() } }
                """)),
        (("cpp/counter.cc", "int count_items() { return 1; }\n"),
            ("cpp/counter_test.cc", """
                #include <gtest/gtest.h>
                int check_count() { return count_items(); }
                TEST(CounterTest, Counts) { check_count(); }
                """)),
        (("php/Counter.php", "<?php class Counter { public function countItems(): int { return 1; } }\n"),
            ("php/tests/CounterTest.php", """
                <?php
                use PHPUnit\Framework\TestCase;
                class CounterTest extends TestCase {
                    public function testCounts(): void { (new Counter())->countItems(); }
                }
                """)),
        (("ruby/counter.rb", "class Counter\n  def count_items; 1; end\nend\n"),
            ("ruby/spec/counter_spec.rb", """
                require 'rspec'
                def check_count; Counter.new.count_items; end
                RSpec.describe Counter do
                  it('counts items') { check_count }
                end
                """)),
        (("scala/Counter.scala", "class Counter { def countItems(): Int = 1 }\n"),
            ("scala/CounterSpec.scala", """
                import munit.FunSuite
                class CounterSpec extends FunSuite {
                  test("counts items") { assertEquals(new Counter().countItems(), 1) }
                }
                """)),
        (("bash/count.sh", "count_items() { echo 1; }\n"),
            ("bash/test/count.bats", "setup() { source count.sh; }\n@test \"counts items\" { run count_items; [ \"$output\" -eq 1 ]; }\n")),
        (("fsharp/Counter.fs", "module Counter\nlet countItems () = 1\n"),
            ("fsharp/tests/CounterTests.fs", """
                module CounterTests
                open Expecto
                let cases = testCase "counts" (fun _ -> Counter.countItems () |> ignore)
                """)),
        (("powershell/Counter.psm1", "function Get-ItemCount { 1 }\n"),
            ("powershell/Counter.Tests.ps1", """
                function Get-CountFixture { Get-ItemCount }
                Describe "counter" {
                    It "counts items" { Get-CountFixture }
                }
                """)),
    ];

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
