using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.RelatedTests;

/// <summary>
///     Verifies static related-test discovery against real frozen Git fixtures.
/// </summary>
public sealed class RelatedTestDiscoveryIntegrationTests
{
    /// <summary>Ranks same-tier tests by workspace locality, then by path when no workspace root is declared.</summary>
    /// <param name="hasWorkspace">Whether the frozen repository declares the pnpm workspace.</param>
    /// <param name="hasLocalPackage">Whether the changed package has its own package manifest.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DiscoverAsync_RanksSameTierTestsByWorkspaceAndPath(bool hasWorkspace, bool hasLocalPackage)
    {
        using var repository = new TemporaryGitRepository();
        var files = new List<(string Path, string Content)>();
        if (hasWorkspace)
        {
            files.Add(("pnpm-workspace.yaml", "packages:\n  - 'packages/*'\n"));
        }

        files.AddRange([
            ("packages/app-a/package.json", "{\"name\":\"app-a\"}"),
            ("packages/app-b/src/Widget.ts", "export class Widget { render() { return 1; } }\n"),
            ("packages/app-a/tests/Widget.test.ts", "import { test } from 'vitest';\ntest('renders', () => {});\n"),
            ("packages/app-b/tests/Widget.test.ts", "import { test } from 'vitest';\ntest('renders here', () => {});\n"),
            ("packages/app-b/tests/Unrelated.test.ts", "import { test } from 'vitest';\ntest('unrelated', () => {});\n"),
        ]);
        if (hasLocalPackage)
        {
            files.Add(("packages/app-b/package.json", "{\"name\":\"app-b\"}"));
        }

        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed same-tier workspace tests", files);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change workspace source", [
            ("packages/app-b/src/Widget.ts", "export class Widget { render() { return 2; } }\n"),
        ]);
        if (hasWorkspace)
        {
            repository.WriteFile("pnpm-workspace.yaml", "packages:\n  - 'packages/app-a'\n");
        }

        var entry = StructuralSnapshotFixture.Modified(repository, before, after, "packages/app-b/src/Widget.ts");
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, [entry]);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        string[] expectedPaths = hasWorkspace && hasLocalPackage
            ? ["packages/app-b/tests/Widget.test.ts", "packages/app-a/tests/Widget.test.ts"]
            : ["packages/app-a/tests/Widget.test.ts", "packages/app-b/tests/Widget.test.ts"];
        Assert.Equal(expectedPaths, discovery.Files.Select(file => file.Path));
        Assert.All(discovery.Files, file => Assert.Equal([RelatedTestLinkKind.FilenameMatch], file.LinkKinds));
        Assert.DoesNotContain(discovery.Files, file => file.Path == "packages/app-b/tests/Unrelated.test.ts");
        Assert.DoesNotContain(discovery.Files, file => file.Path.EndsWith("package.json", StringComparison.Ordinal));
        Assert.DoesNotContain(discovery.Files, file => file.Path == "pnpm-workspace.yaml");
    }

    /// <summary>
    ///     Asynchronously links unchanged test files across all five languages by references and filename stems.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_LinksTestFilesAcrossFiveLanguages()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed sources and tests", [
            ("src/PaymentClient.cs", CSharpSource("Process")),
            ("tests/PaymentClientTests.cs", CSharpTests("PaymentClient", "Process")),
            ("src/paymentClient.ts", TypeScriptSource("process")),
            ("src/paymentClient.test.ts", TypeScriptTest),
            ("src/payment.py", PythonSource("process")),
            ("tests/test_payment.py", PythonTest),
            ("src/payment.go", GoSource("Process")),
            ("src/payment_test.go", GoTest),
            ("src/payment.rs", RustSource("process")),
            ("tests/payment.rs", RustTest),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change sources", [
            ("src/PaymentClient.cs", CSharpSource("Refund")),
            ("src/paymentClient.ts", TypeScriptSource("refund")),
            ("src/payment.py", PythonSource("refund")),
            ("src/payment.go", GoSource("Refund")),
            ("src/payment.rs", RustSource("refund")),
        ]);
        var changedPaths = new[] { "src/PaymentClient.cs", "src/paymentClient.ts", "src/payment.py", "src/payment.go", "src/payment.rs" };
        var entries = changedPaths
            .Select(path => StructuralSnapshotFixture.Modified(repository, before, after, path))
            .ToArray();
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, entries);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        Assert.Equal(5, discovery.Files.Count);
        Assert.Equal(5, discovery.TotalLinkedFiles);
        Assert.False(discovery.Truncated);
        AssertLinked(discovery, "tests/PaymentClientTests.cs", "src/PaymentClient.cs");
        AssertLinked(discovery, "src/paymentClient.test.ts", "src/paymentClient.ts");
        AssertLinked(discovery, "tests/test_payment.py", "src/payment.py");
        AssertLinked(discovery, "src/payment_test.go", "src/payment.go");
        AssertLinked(discovery, "tests/payment.rs", "src/payment.rs");
        Assert.All(discovery.Files, file =>
        {
            Assert.Contains(RelatedTestLinkKind.SymbolReference, file.LinkKinds);
            Assert.Contains(RelatedTestLinkKind.FilenameMatch, file.LinkKinds);
            Assert.NotEmpty(file.TestCases);
        });
        Assert.Equal(5, discovery.Diagnostics.ConfirmedTestFileCount);
    }

    /// <summary>
    ///     Asynchronously links related tests for the additional bundled grammar languages.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_LinksTestsForAdditionalBundledLanguages()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed bundled language sources and tests", [
            ("src/PaymentService.java", "public class PaymentService { public void charge() {} }\n"),
            ("src/payment.cc", "class Payment { public: void charge() {} };\n"),
            ("src/Payment.php", "<?php class Payment { public function charge() {} }\n"),
            ("src/payment.rb", "class Payment\n  def charge; end\nend\n"),
            ("src/Payment.scala", "class Payment { def charge(): Unit = () }\n"),
            ("src/deploy.sh", "deploy_app() { echo deploy; }\n"),
            ("src/Button.vue", "<script lang=\"ts\">export class Button { click(): void {} }</script>\n"),
            ("src/check.c", "void check_payment(void) {}\n"),
            ("src/test/java/PaymentServiceTests.java", "class PaymentServiceTests { void helper() { new PaymentService().charge(); } }\n"),
            ("src/test/java/PaymentServiceTest.java", JavaPaymentTest("charge")),
            ("src/payment_test.cc", "#include <gtest/gtest.h>\nTEST(PaymentTest, Charges) { Payment p; p.charge(); }\n"),
            ("tests/PaymentTest.php", """
                <?php
                use PHPUnit\Framework\TestCase;
                class PaymentTest extends TestCase {
                    public function testCharge() { (new Payment())->charge(); }
                }
                """),
            ("spec/payment_spec.rb", "require 'rspec'\nRSpec.describe Payment do\n  it('charges') { Payment.new.charge }\nend\n"),
            ("src/PaymentSpec.scala", """
                import munit.FunSuite
                class PaymentSpec extends FunSuite {
                  test("charges") { new Payment().charge() }
                }
                """),
            ("test/deploy.bats", "@test \"deploys\" { run deploy_app; [ \"$status\" -eq 0 ]; }\n"),
            ("src/Button.test.ts", "import { describe, it } from 'vitest';\nimport { Button } from './Button.vue';\ndescribe('Button', () => { it('clicks', () => new Button().click()); });\n"),
            ("src/Button.test.js", "import { it } from 'vitest';\nit('renders by default', () => {});\n"),
            ("tests/check_test.c", "void test_payment(void) { check_payment(); }\n"),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change bundled language sources", [
            ("src/PaymentService.java", "public class PaymentService { public void charge() {} public void refund() {} }\n"),
            ("src/payment.cc", "class Payment { public: void charge() {} void refund() {} };\n"),
            ("src/Payment.php", "<?php class Payment { public function charge() {} public function refund() {} }\n"),
            ("src/payment.rb", "class Payment\n  def charge; end\n  def refund; end\nend\n"),
            ("src/Payment.scala", "class Payment { def charge(): Unit = (); def refund(): Unit = () }\n"),
            ("src/deploy.sh", "deploy_app() { echo deploy; }\nrollback_app() { echo rollback; }\n"),
            ("src/Button.vue", "<script lang=\"ts\">export class Button { click(): void {} reset(): void {} }</script>\n"),
            ("src/check.c", "void check_payment(void) {}\nvoid check_refund(void) {}\n"),
            ("src/test/java/PaymentServiceTest.java", JavaPaymentTest("refund")),
        ]);
        var changedPaths = new[]
        {
            "src/PaymentService.java", "src/payment.cc", "src/Payment.php", "src/payment.rb", "src/Payment.scala",
            "src/deploy.sh", "src/Button.vue", "src/check.c", "src/test/java/PaymentServiceTest.java",
        };
        var entries = changedPaths
            .Select(path => StructuralSnapshotFixture.Modified(repository, before, after, path))
            .ToArray();
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, entries);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        Assert.Equal(9, discovery.Files.Count);
        var changedJavaTest = AssertAdditionalLinked(
            discovery, "src/test/java/PaymentServiceTest.java", "src/PaymentService.java", "java", TestFramework.Testng);
        Assert.Contains(RelatedTestLinkKind.Changed, changedJavaTest.LinkKinds);
        AssertAdditionalLinked(discovery, "src/payment_test.cc", "src/payment.cc", "cpp", TestFramework.GoogleTest);
        AssertAdditionalLinked(discovery, "tests/PaymentTest.php", "src/Payment.php", "php", TestFramework.Phpunit);
        AssertAdditionalLinked(discovery, "spec/payment_spec.rb", "src/payment.rb", "ruby", TestFramework.Rspec);
        AssertAdditionalLinked(discovery, "src/PaymentSpec.scala", "src/Payment.scala", "scala", TestFramework.Munit);
        AssertAdditionalLinked(discovery, "test/deploy.bats", "src/deploy.sh", "bash", TestFramework.Bats);
        AssertAdditionalLinked(discovery, "src/Button.test.ts", "src/Button.vue", "typescript", TestFramework.Vitest);
        AssertAdditionalLinked(discovery, "tests/check_test.c", "src/check.c", "c", null);
        var javaScriptTest = Assert.Single(discovery.Files, file => file.Path == "src/Button.test.js");
        Assert.Equal(["src/Button.vue"], javaScriptTest.LinkedChangedPaths);
        Assert.Equal([RelatedTestLinkKind.FilenameMatch], javaScriptTest.LinkKinds);
        Assert.Equal("javascript", javaScriptTest.Language);
        Assert.Equal(TestFramework.Vitest, javaScriptTest.TestFramework);
        Assert.DoesNotContain(discovery.Files, file => file.Path == "src/test/java/PaymentServiceTests.java");
    }

    /// <summary>Links Kotlin, F#, and PowerShell tests to changed declarations in a frozen repository.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_LinksKotlinFSharpAndPowerShellTests()
    {
        const string kotlin = "src/main/kotlin/billing/PaymentService.kt";
        const string junit = "src/test/kotlin/billing/PaymentServiceTest.kt";
        const string kotest = "src/androidTest/kotlin/billing/PaymentSpec.kt";
        const string fsharp = "Payment/Payment.fs";
        const string expecto = "Payment.Tests/PaymentTests.fs";
        const string powershell = "Deploy.psm1";
        const string pester = "Deploy.Tests.ps1";
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed payment and deploy sources and tests", [
            (kotlin, "class PaymentService { fun chargePayment() = 1 }"),
            (junit, "import org.junit.jupiter.api.Test\nclass PaymentServiceTest { @Test fun charges() { PaymentService().chargePayment() } }"),
            (kotest, """
                import io.kotest.core.spec.style.FunSpec
                class PaymentSpec : FunSpec({
                    test("charges") { PaymentService().chargePayment() }
                })
                """),
            (fsharp, "module Payment\nlet chargeInvoice amount = amount + 1"),
            (expecto, """
                module PaymentTests
                open Expecto
                let cases = testCase "charges" (fun _ -> Payment.chargeInvoice 10 |> ignore)
                """),
            (powershell, "function Invoke-Deploy { 'before' }"),
            (pester, """
                Describe "deploy" {
                    It "starts deployment" { invoke-deploy }
                }
                """),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change payment and deploy behavior", [
            (kotlin, "class PaymentService { fun chargePayment() = 2 }"),
            (junit, "import org.junit.jupiter.api.Test\nclass PaymentServiceTest { @Test fun chargesPayment() { PaymentService().chargePayment() } }"),
            (fsharp, "module Payment\nlet chargeInvoice amount = amount + 2"),
            (powershell, "function Invoke-Deploy { 'after' }"),
        ]);
        var entries = new[] { kotlin, junit, fsharp, powershell }
            .Select(path => StructuralSnapshotFixture.Modified(repository, before, after, path))
            .ToArray();
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, entries);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        Assert.Equal(4, discovery.Files.Count);
        var junitFile = AssertAdditionalLinked(discovery, junit, kotlin, SymbolLanguageIds.Kotlin, TestFramework.Junit);
        Assert.Equal([kotlin], junitFile.LinkedChangedPaths);
        Assert.Equal(3, junitFile.LinkKinds.Count);
        Assert.Contains(RelatedTestLinkKind.Changed, junitFile.LinkKinds);
        Assert.Contains("chargePayment", junitFile.LinkedSymbols);
        Assert.Equal("chargesPayment", Assert.Single(junitFile.TestCases).Name);

        var kotestFile = Assert.Single(discovery.Files, file => file.Path == kotest);
        Assert.Equal(SymbolLanguageIds.Kotlin, kotestFile.Language);
        Assert.Equal(TestFramework.Kotest, kotestFile.TestFramework);
        Assert.Equal([kotlin], kotestFile.LinkedChangedPaths);
        Assert.Equal([RelatedTestLinkKind.SymbolReference], kotestFile.LinkKinds);
        Assert.Contains("chargePayment", kotestFile.LinkedSymbols);
        Assert.Equal("charges", Assert.Single(kotestFile.TestCases).Name);

        var expectoFile = AssertAdditionalLinked(discovery, expecto, fsharp, SymbolLanguageIds.FSharp, TestFramework.Expecto);
        Assert.Equal([fsharp], expectoFile.LinkedChangedPaths);
        Assert.Equal(2, expectoFile.LinkKinds.Count);
        Assert.Contains("chargeInvoice", expectoFile.LinkedSymbols);
        Assert.Equal("charges", Assert.Single(expectoFile.TestCases).Name);

        var pesterFile = AssertAdditionalLinked(discovery, pester, powershell, SymbolLanguageIds.PowerShell, TestFramework.Pester);
        Assert.Equal([powershell], pesterFile.LinkedChangedPaths);
        Assert.Equal(2, pesterFile.LinkKinds.Count);
        Assert.Contains("Invoke-Deploy", pesterFile.LinkedSymbols);
        Assert.Equal("starts deployment", Assert.Single(pesterFile.TestCases).Name);
    }

    /// <summary>
    ///     Asynchronously excludes helper files and refuses stop-name or short-name links without qualification.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_ExcludesHelpersAndUnqualifiedStopNames()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed tasks", [
            ("src/tasks.py", """
def Setup():
    return 1

def ab():
    return 2
"""),
            ("tests/unrelated_test.py", """
def test_it():
    Setup()
    ab()
"""),
            ("tests/other_test.py", """
from tasks import Setup

def test_it():
    Setup()
"""),
            ("tests/helpers.py", """
def helper():
    return 1
"""),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change tasks", [
            ("src/tasks.py", """
def Setup():
    return 1

def ab():
    return 2

def added():
    return 3
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(
            repository, before, after, [StructuralSnapshotFixture.Modified(repository, before, after, "src/tasks.py")]);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        var linked = Assert.Single(discovery.Files);
        Assert.Equal("tests/other_test.py", linked.Path);
        Assert.Equal([RelatedTestLinkKind.SymbolReference], linked.LinkKinds);
        Assert.Equal(["src/tasks.py"], linked.LinkedChangedPaths);
        Assert.Equal(["Setup"], linked.LinkedSymbols);
        Assert.DoesNotContain(discovery.Files, file => file.Path is "tests/unrelated_test.py" or "tests/helpers.py");
        Assert.True(discovery.Diagnostics.HelperFileCount >= 1);
    }

    /// <summary>
    ///     Asynchronously links a deleted source through its before-side symbol names.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_LinksDeletedSourceThroughBeforeSymbols()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed removed", [
            ("src/RemovedClient.cs", """
public class RemovedClient
{
    public void Refund() { }
}
"""),
            ("tests/RemovedClientTests.cs", """
public class RemovedClientTests
{
    [Fact]
    public void Refunds()
    {
        var client = new RemovedClient();
        client.Refund();
    }
}
"""),
            ("src/Gone.cs", "// removed without declarations\n"),
            ("tests/OtherTests.cs", """
public class OtherTests
{
    [Fact]
    public void Runs() { }
}
"""),
        ]);
        var after = StructuralSnapshotFixture.DeleteFiles(
            repository, "remove sources", ["src/RemovedClient.cs", "src/Gone.cs"]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, [
            StructuralSnapshotFixture.Deleted(repository, before, "src/RemovedClient.cs"),
            StructuralSnapshotFixture.Deleted(repository, before, "src/Gone.cs"),
        ]);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        var linked = Assert.Single(discovery.Files);
        Assert.Equal("tests/RemovedClientTests.cs", linked.Path);
        Assert.Contains(RelatedTestLinkKind.SymbolReference, linked.LinkKinds);
        Assert.Contains(RelatedTestLinkKind.FilenameMatch, linked.LinkKinds);
        Assert.Contains("src/RemovedClient.cs", linked.LinkedChangedPaths);
        Assert.Contains("RemovedClient", linked.LinkedSymbols);
        Assert.DoesNotContain("tests/OtherTests.cs", discovery.Files.Select(file => file.Path));
    }

    /// <summary>
    ///     Asynchronously ranks changed links first, then reference counts, then filename matches.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_RanksChangedThenReferenceCountThenFilenameMatch()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed ranking", [
            ("src/Alpha.cs", "public class AlphaClient { public void Process() { } }\n"),
            ("src/Beta.cs", "public class BetaClient { public void First() { } }\npublic class BetaService { public void Second() { } }\n"),
            ("src/Gamma.cs", "public class GammaClient { public void Third() { } }\n"),
            ("tests/BetaTests.cs", ReferenceTest("BetaClient", "BetaService")),
            ("tests/GammaTests.cs", EmptyTest("GammaTests", "GammaRuns")),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change ranking sources", [
            ("src/Alpha.cs", "public class AlphaClient { public void Process() { } public void Refund() { } }\n"),
            ("src/Beta.cs",
                "public class BetaClient { public void First() { } public void Refund() { } }\n" +
                "public class BetaService { public void Second() { } }\n"),
            ("src/Gamma.cs", "public class GammaClient { public void Third() { } public void Refund() { } }\n"),
            ("tests/AlphaTests.cs", EmptyTest("AlphaTests", "AlphaRuns")),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, [
            StructuralSnapshotFixture.Modified(repository, before, after, "src/Alpha.cs"),
            StructuralSnapshotFixture.Modified(repository, before, after, "src/Beta.cs"),
            StructuralSnapshotFixture.Modified(repository, before, after, "src/Gamma.cs"),
            StructuralSnapshotFixture.Added(repository, after, "tests/AlphaTests.cs"),
        ]);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        Assert.Equal(3, discovery.Files.Count);
        Assert.Equal("tests/AlphaTests.cs", discovery.Files[0].Path);
        Assert.Equal("tests/BetaTests.cs", discovery.Files[1].Path);
        Assert.Equal("tests/GammaTests.cs", discovery.Files[2].Path);
        Assert.Contains(RelatedTestLinkKind.Changed, discovery.Files[0].LinkKinds);
        Assert.Equal(2, discovery.Files[1].LinkedSymbols.Count);
        Assert.Equal([RelatedTestLinkKind.FilenameMatch], discovery.Files[2].LinkKinds);
    }

    /// <summary>Ranks an outside-workspace symbol reference before an in-workspace filename match.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_RanksOutsideWorkspaceSymbolReferenceBeforeLocalFilenameMatch()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed workspace link tiers", [
            ("pnpm-workspace.yaml", "packages:\n  - 'packages/app-a'\n"),
            ("packages/app-a/package.json", "{\"name\":\"app-a\"}"),
            ("packages/app-a/src/Widget.ts", "export class Widget { render() { return 1; } }\n"),
            ("packages/app-a/tests/Widget.test.ts", "import { it } from 'vitest';\nit('renders', () => {});\n"),
            ("other/Other.test.ts", "import { it } from 'vitest';\nimport { Widget } from '../packages/app-a/src/Widget';\nit('renders', () => new Widget().render());\n"),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change workspace target", [
            ("packages/app-a/src/Widget.ts", "export class Widget { render() { return 2; } }\n"),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, [
            StructuralSnapshotFixture.Modified(repository, before, after, "packages/app-a/src/Widget.ts"),
        ]);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        Assert.Equal(["other/Other.test.ts", "packages/app-a/tests/Widget.test.ts"], discovery.Files.Select(file => file.Path));
        Assert.Equal([RelatedTestLinkKind.SymbolReference], discovery.Files[0].LinkKinds);
        Assert.Contains("Widget", discovery.Files[0].LinkedSymbols);
        Assert.Equal([RelatedTestLinkKind.FilenameMatch], discovery.Files[1].LinkKinds);
        Assert.Equal(["packages/app-a/src/Widget.ts"], discovery.Files[0].LinkedChangedPaths);
    }

    /// <summary>
    ///     Asynchronously never links a changed test file to itself or its own declarations.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_ChangedTestFileDoesNotLinkToItself()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed self link", [
            ("src/Alpha.cs", "public class AlphaClient { public void Process() { } }\n"),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change source and add test", [
            ("src/Alpha.cs", "public class AlphaClient { public void Process() { } public void Refund() { } }\n"),
            ("tests/AlphaTests.cs", """
public class AlphaTests
{
    [Fact]
    public void AlphaRuns()
    {
        var client = new AlphaClient();
        client.Refund();
    }
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, [
            StructuralSnapshotFixture.Modified(repository, before, after, "src/Alpha.cs"),
            StructuralSnapshotFixture.Added(repository, after, "tests/AlphaTests.cs"),
        ]);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        var linked = Assert.Single(discovery.Files);
        Assert.Equal("tests/AlphaTests.cs", linked.Path);
        Assert.Equal(["src/Alpha.cs"], linked.LinkedChangedPaths);
        Assert.DoesNotContain("tests/AlphaTests.cs", linked.LinkedChangedPaths);
        Assert.Equal(["AlphaClient", "Refund"], linked.LinkedSymbols);
        Assert.DoesNotContain("AlphaTests", linked.LinkedSymbols);
        Assert.DoesNotContain("AlphaRuns", linked.LinkedSymbols);
    }

    /// <summary>
    ///     Asynchronously enforces the candidate, published-file, and per-file case caps with explicit totals.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task DiscoverAsync_EnforcesCandidateFileAndCaseCaps()
    {
        using var repository = new TemporaryGitRepository();
        var files = new List<(string Path, string Content)>
        {
            ("tests/A00ManyTests.cs", ManyTests(35)),
        };
        for (var index = 0; index < 260; index++)
        {
            files.Add(($"tests/T{index:000}Tests.cs", EmptyTest($"T{index:000}Tests", $"T{index:000}Runs")));
        }

        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed many tests", files);
        var entries = files
            .Select(file => StructuralSnapshotFixture.Added(repository, head, file.Path))
            .ToArray();
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, head, head, entries);
        var service = StructuralServiceFactory.CreateDiscoveryService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.DiscoverAsync(Path.GetFullPath(repository.RootPath), snapshot, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var discovery = Assert.IsType<RelatedTestDiscovery>(result.Data);
        Assert.Equal(261, discovery.Diagnostics.CandidateFileCount);
        Assert.Equal(250, discovery.Diagnostics.CandidateFilesRead);
        Assert.True(discovery.Diagnostics.CandidateCapExceeded);
        Assert.Equal(250, discovery.TotalLinkedFiles);
        Assert.Equal(40, discovery.Files.Count);
        Assert.Equal(35 + 249, discovery.TotalLinkedCases);
        Assert.True(discovery.Truncated);
        var many = Assert.Single(discovery.Files, file => file.Path == "tests/A00ManyTests.cs");
        Assert.Equal(30, many.TestCases.Count);
    }

    private static void AssertLinked(RelatedTestDiscovery discovery, string testPath, string changedPath)
    {
        var file = Assert.Single(discovery.Files, candidate => candidate.Path == testPath);
        Assert.Contains(changedPath, file.LinkedChangedPaths);
        Assert.Matches("^[0-9a-f]{40}$", file.ObjectId);
        Assert.False(string.IsNullOrWhiteSpace(file.Language));
    }

    private static RelatedTestFile AssertAdditionalLinked(
        RelatedTestDiscovery discovery,
        string testPath,
        string changedPath,
        string language,
        TestFramework? framework)
    {
        var file = Assert.Single(discovery.Files, candidate => candidate.Path == testPath);
        Assert.Contains(changedPath, file.LinkedChangedPaths);
        Assert.Equal(language, file.Language);
        Assert.Equal(framework, file.TestFramework);
        Assert.Contains(RelatedTestLinkKind.SymbolReference, file.LinkKinds);
        Assert.Contains(RelatedTestLinkKind.FilenameMatch, file.LinkKinds);
        Assert.NotEmpty(file.TestCases);
        return file;
    }

    private static string JavaPaymentTest(string method) => $$"""
import org.testng.annotations.Test;
class PaymentServiceTest {
    @Test public void charges() { new PaymentService().{{method}}(); }
}
""";

    private static string CSharpSource(string method) => $$"""
public class PaymentClient
{
    public void {{method}}() { }
}
""";

    private static string CSharpTests(string type, string method) => $$"""
public class PaymentClientTests
{
    [Fact]
    public void Pays()
    {
        var client = new {{type}}();
        client.{{method}}();
    }
}
""";

    private static string TypeScriptSource(string method) => $$"""
export class PaymentClient {
  {{method}}(): void {}
}
""";

    private const string TypeScriptTest = """
import { PaymentClient } from './paymentClient';
import { it } from 'vitest';
it('pays', () => { const c = new PaymentClient(); c.process(); });
""";

    private static string PythonSource(string method) => $$"""
class PaymentClient:
    def {{method}}(self):
        return 1
""";

    private const string PythonTest = """
from payment import PaymentClient

def test_pays():
    client = PaymentClient()
    client.process()
""";

    private static string GoSource(string method) => $$"""
package payment

type Client struct { Name string }

func (c *Client) {{method}}() {}
""";

    private const string GoTest = """
package payment

func TestPays(t *testing.T) {
    c := Client{}
    c.Process()
}
""";

    private static string RustSource(string method) => $$"""
pub struct PaymentClient { pub name: String }

impl PaymentClient {
    pub fn {{method}}(&self) {}
}
""";

    private const string RustTest = """
use crate::PaymentClient;

#[test]
fn pays() {
    let c = PaymentClient { name: String::new() };
}
""";

    private static string ReferenceTest(string first, string second) => $$"""
public class ReferenceTests
{
    [Fact]
    public void Exercises()
    {
        var first = new {{first}}();
        var second = new {{second}}();
    }
}
""";

    private static string EmptyTest(string className, string methodName = "Runs") => $$"""
public class {{className}}
{
    [Fact]
    public void {{methodName}}() { }
}
""";

    private static string ManyTests(int count)
    {
        var methods = string.Join(
            '\n', Enumerable.Range(0, count).Select(index => $"    [Fact]\n    public void Case{index:00}() {{ }}"));
        return $"public class ManyTests\n{{\n{methods}\n}}\n";
    }
}
