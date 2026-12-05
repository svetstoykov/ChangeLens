using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Infrastructure.Analysis.Symbols.Services;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.Symbols;

/// <summary>
///     Verifies Tree-sitter symbol extraction against representative source fixtures.
/// </summary>
public sealed class SymbolExtractionIntegrationTests
{
    /// <summary>
    ///     Extracts C# declarations, test declarations, and references with 1-based spans.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsCSharpDeclarationsAndTests()
    {
        var source = """
using System;

namespace Demo;

public class PaymentTests
{
    [Fact]
    public void Pays()
    {
        var client = new PaymentClient();
        client.Process();
    }

    [Theory]
    [InlineData(1)]
    public void Refunds(int x) { }
}

public class PaymentClient
{
    public string Name { get; set; }
    public const int Limit = 5;
    public int Count;
    public void Process() { Helper.Run(); }
}
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.CSharp, "Tests/PaymentTests.cs", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "Demo", null, SymbolKind.Module, 3, 3);
        AssertSymbol(extraction, "PaymentTests", null, SymbolKind.Type, 5, 17);
        AssertSymbol(extraction, "Pays", "PaymentTests", SymbolKind.Method, 7, 12);
        AssertSymbol(extraction, "Refunds", "PaymentTests", SymbolKind.Method, 14, 16);
        AssertSymbol(extraction, "PaymentClient", null, SymbolKind.Type, 19, 25);
        AssertSymbol(extraction, "Name", "PaymentClient", SymbolKind.Property, 21, 21);
        AssertSymbol(extraction, "Limit", "PaymentClient", SymbolKind.Constant, 22, 22);
        AssertSymbol(extraction, "Count", "PaymentClient", SymbolKind.Field, 23, 23);
        AssertSymbol(extraction, "Process", "PaymentClient", SymbolKind.Method, 24, 24);
        AssertTest(extraction, "Pays", 8, TestFramework.Xunit);
        AssertTest(extraction, "Refunds", 16, TestFramework.Xunit);
        Assert.Contains(extraction.References, reference => reference.Name == "PaymentClient");
        Assert.Contains(extraction.References, reference => reference.Name == "Process" && reference.ContainerName == "client");
    }

    /// <summary>
    ///     Extracts TypeScript declarations and Vitest test declarations.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsTypeScriptDeclarationsAndTests()
    {
        var source = """
import { PaymentClient } from './paymentClient';
import { test, it, describe } from 'vitest';
describe('payment', () => {
  it('pays', () => { const c = new PaymentClient(); c.process(); });
  test('refunds', () => {});
});
export class OrderService {
  private client: PaymentClient;
  process(): void { this.client.process(); }
}
export const MAX = 10;
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.TypeScript, "src/paymentClient.test.ts", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "OrderService", null, SymbolKind.Type, 7, 10);
        AssertSymbol(extraction, "client", "OrderService", SymbolKind.Field, 8, 8);
        AssertSymbol(extraction, "process", "OrderService", SymbolKind.Method, 9, 9);
        AssertSymbol(extraction, "MAX", null, SymbolKind.Constant, 11, 11);
        AssertTest(extraction, "pays", 4, TestFramework.Vitest);
        AssertTest(extraction, "refunds", 5, TestFramework.Vitest);
        Assert.DoesNotContain(extraction.TestDeclarations, test => test.Name == "payment");
        Assert.Contains(extraction.References, reference => reference.Name == "PaymentClient" && reference.Kind == SymbolReferenceKind.Imported);
    }

    /// <summary>
    ///     Does not record TypeScript test calls outside a test file path.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_TypeScriptNonTestFileDoesNotEmitTestDeclarations()
    {
        var source = """
import { test } from 'vitest';
test('pays', () => {});
export class PaymentClient { process(): void {} }
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.TypeScript, "src/paymentClient.ts", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        Assert.Empty(extraction.TestDeclarations);
        Assert.Contains(extraction.Symbols, symbol => symbol.Name == "PaymentClient" && symbol.Kind == SymbolKind.Type);
    }

    /// <summary>
    ///     Extracts JavaScript declarations and test declarations.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsJavaScriptDeclarationsAndTests()
    {
        var source = """
import { PaymentClient } from './paymentClient';
import { test, it } from 'vitest';
it('pays', () => { const c = new PaymentClient(); c.process(); });
class OrderService { process() { this.client.process(); } }
export const MAX = 10;
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.JavaScript, "src/paymentClient.test.js", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "OrderService", null, SymbolKind.Type, 4, 4);
        AssertSymbol(extraction, "process", "OrderService", SymbolKind.Method, 4, 4);
        AssertSymbol(extraction, "MAX", null, SymbolKind.Constant, 5, 5);
        AssertTest(extraction, "pays", 3, TestFramework.Vitest);
    }

    /// <summary>
    ///     Extracts Python declarations and pytest or unittest test declarations.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsPythonDeclarationsAndTests()
    {
        var source = """
from payment import PaymentClient

class TestPayment:
    def test_pays(self):
        client = PaymentClient()
        client.process()

def test_refund():
    pass
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Python, "tests/test_payment.py", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "TestPayment", null, SymbolKind.Type, 3, 6);
        AssertSymbol(extraction, "test_pays", "TestPayment", SymbolKind.Method, 4, 6);
        AssertSymbol(extraction, "test_refund", null, SymbolKind.Function, 8, 9);
        AssertTest(extraction, "test_pays", 4, TestFramework.Unittest);
        AssertTest(extraction, "test_refund", 8, TestFramework.Pytest);
    }

    /// <summary>
    ///     Extracts Go declarations and standard testing declarations.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsGoDeclarationsAndTests()
    {
        var source = """
package payment

import "fmt"

type Client struct { Name string }

func (c *Client) Process() { fmt.Println(c.Name) }

func TestPays(t *testing.T) { helper() }
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Go, "payment_test.go", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "Client", null, SymbolKind.Type, 5, 5);
        AssertSymbol(extraction, "Name", "Client", SymbolKind.Field, 5, 5);
        AssertSymbol(extraction, "Process", "Client", SymbolKind.Method, 7, 7);
        AssertSymbol(extraction, "TestPays", null, SymbolKind.Function, 9, 9);
        AssertTest(extraction, "TestPays", 9, TestFramework.GoTest);
    }

    /// <summary>
    ///     Extracts Rust declarations and built-in test declarations.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsRustDeclarationsAndTests()
    {
        var source = """
use std::fmt;

pub struct PaymentClient { pub name: String }
impl PaymentClient {
    pub fn process(&self) -> i32 { 1 }
}

#[test]
fn pays() { helper(); }

#[tokio::test]
async fn async_pays() {}
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Rust, "tests/payment.rs", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "PaymentClient", null, SymbolKind.Type, 3, 3);
        AssertSymbol(extraction, "name", "PaymentClient", SymbolKind.Field, 3, 3);
        AssertSymbol(extraction, "process", "PaymentClient", SymbolKind.Method, 5, 5);
        AssertSymbol(extraction, "pays", null, SymbolKind.Function, 9, 9);
        AssertSymbol(extraction, "async_pays", null, SymbolKind.Function, 12, 12);
        AssertTest(extraction, "pays", 9, TestFramework.RustTest);
        AssertTest(extraction, "async_pays", 12, TestFramework.RustTest);
        Assert.DoesNotContain(extraction.TestDeclarations, test => test.Name == "process");
    }

    /// <summary>
    ///     Excludes declarations that intersect syntax-error nodes and counts them.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExcludesSyntaxErrorDeclarations()
    {
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(
                SymbolLanguageIds.CSharp,
                "Broken.cs",
                "public class Broken { void M( { }",
                TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        var broken = Assert.Single(extraction.Symbols);
        Assert.True(broken.HasSyntaxError);
        Assert.Empty(extraction.VerifiedSymbols);
        Assert.Equal(1, extraction.Diagnostics.SyntaxErrorSymbolCount);
        Assert.NotEmpty(extraction.Diagnostics.SyntaxErrorSpans);
    }

    /// <summary>
    ///     Returns a file-level skip for an unsupported language.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_UnsupportedLanguageReturnsFileLevelSkip()
    {
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync("unknown", "notes.txt", "text", TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(SymbolErrorCode.UnsupportedLanguage, result.Errors[0].Code);
    }

    /// <summary>
    ///     Returns a file-level skip for source above the parse size bound.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_OversizeSourceReturnsFileLevelSkip()
    {
        var source = new string('a', SymbolLimits.MaximumSourceBytes + 1);
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.CSharp, "Huge.cs", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(SymbolErrorCode.SourceTooLarge, result.Errors[0].Code);
    }

    /// <summary>
    ///     Returns a logged file-level skip when a parse exceeds its allowed time.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_TimeoutReturnsLoggedFileLevelSkip()
    {
        var logger = new RecordingLogger<TreeSitterSymbolExtractor>();
        var extractor = StructuralServiceFactory.CreateExtractor(logger, TimeSpan.Zero);

        var result = await extractor.ExtractAsync(
            SymbolLanguageIds.CSharp, "Slow.cs", "public class Slow { }", TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(SymbolErrorCode.ParseTimedOut, result.Errors[0].Code);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning);
    }

    private static void AssertSymbol(
        SymbolExtractionResult extraction,
        string name,
        string? containerName,
        SymbolKind kind,
        int startLine,
        int endLine)
    {
        var symbol = Assert.Single(extraction.Symbols, candidate => candidate.Name == name && candidate.Kind == kind);
        Assert.Equal(containerName, symbol.ContainerName);
        Assert.Equal(startLine, symbol.StartLine);
        Assert.Equal(endLine, symbol.EndLine);
        Assert.False(symbol.HasSyntaxError);
    }

    private static void AssertTest(SymbolExtractionResult extraction, string name, int line, TestFramework framework)
    {
        var test = Assert.Single(extraction.TestDeclarations, candidate => candidate.Name == name);
        Assert.Equal(line, test.Line);
        Assert.Equal(framework, test.Framework);
    }
}
