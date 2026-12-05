using ChangeLens.Core.Analysis.RelatedTests.Models;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.RelatedTests;

/// <summary>
///     Verifies static related-test discovery against real frozen Git fixtures.
/// </summary>
public sealed class RelatedTestDiscoveryIntegrationTests
{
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
