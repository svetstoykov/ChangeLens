using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Interfaces;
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

    /// <summary>Extracts Java declarations and JUnit tests.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsJavaDeclarationsAndTests()
    {
        var source = """
import org.junit.jupiter.api.Test;
class PaymentServiceTest {
    void pays() {
        PaymentClient client = new PaymentClient();
        client.process();
    }
    @Test void refunds() { helper(); }
}
class PaymentClient { void process() {} }
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Java, "PaymentServiceTest.java", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "PaymentServiceTest", null, SymbolKind.Type, 2, 8);
        AssertSymbol(extraction, "pays", "PaymentServiceTest", SymbolKind.Method, 3, 6);
        AssertSymbol(extraction, "PaymentClient", null, SymbolKind.Type, 9, 9);
        AssertSymbol(extraction, "process", "PaymentClient", SymbolKind.Method, 9, 9);
        AssertTest(extraction, "refunds", 7, TestFramework.Junit);
        Assert.Contains(extraction.References, reference => reference.Name == "Test" && reference.Kind == SymbolReferenceKind.Imported);
        Assert.Contains(extraction.References, reference => reference.Name == "process" && reference.Kind == SymbolReferenceKind.Called);
    }

    /// <summary>Extracts C declarations and Unity tests.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsCDeclarationsAndTests()
    {
        var source = """
#include "unity.h"
struct Payment { int value; };
int payment_total(struct Payment *payment) {
    return payment->value;
}
void test_payment_total(void) {
    payment_total(0);
}
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.C, "payment_test.c", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "Payment", null, SymbolKind.Type, 2, 2);
        AssertSymbol(extraction, "value", "Payment", SymbolKind.Field, 2, 2);
        AssertSymbol(extraction, "payment_total", null, SymbolKind.Function, 3, 5);
        AssertSymbol(extraction, "test_payment_total", null, SymbolKind.Function, 6, 8);
        AssertTest(extraction, "test_payment_total", 6, TestFramework.Unity);
        Assert.Contains(extraction.References, reference => reference.Name == "payment_total");
    }

    /// <summary>Extracts C++ declarations and GoogleTest cases.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsCppDeclarationsAndTests()
    {
        var source = """
#include <gtest/gtest.h>
class PaymentClient {
public:
    void process() {}
};
TEST(PaymentClient, Pays) {
    PaymentClient client;
    client.process();
}
""";
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Cpp, "payment_test.cpp", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "PaymentClient", null, SymbolKind.Type, 2, 5);
        AssertSymbol(extraction, "process", "PaymentClient", SymbolKind.Method, 4, 4);
        AssertTest(extraction, "PaymentClient.Pays", 6, TestFramework.GoogleTest);
        Assert.Contains(extraction.References, reference => reference.Name == "PaymentClient");
        Assert.Contains(extraction.References, reference => reference.Name == "process" && reference.ContainerName == "client");
    }

    /// <summary>Extracts PHP declarations and PHPUnit tests.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsPhpDeclarationsAndTests()
    {
        var source = """
    <?php
    class PaymentTest {
        public function testPays(): void {
            $client = new PaymentClient();
            $client->process();
        }
    }
    class PaymentClient {
        public function process(): void {}
    }
    """;
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Php, "PaymentTest.php", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "PaymentTest", null, SymbolKind.Type, 2, 7);
        AssertSymbol(extraction, "testPays", "PaymentTest", SymbolKind.Method, 3, 6);
        AssertSymbol(extraction, "PaymentClient", null, SymbolKind.Type, 8, 10);
        AssertSymbol(extraction, "process", "PaymentClient", SymbolKind.Method, 9, 9);
        AssertTest(extraction, "testPays", 3, TestFramework.Phpunit);
        Assert.Contains(extraction.References, reference => reference.Name == "PaymentClient");
        Assert.Contains(extraction.References, reference => reference.Name == "process" && reference.Kind == SymbolReferenceKind.Called);
    }

    /// <summary>Extracts Ruby declarations and RSpec examples.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsRubyDeclarationsAndTests()
    {
        var source = """
    class PaymentClient
      def process
        helper
      end
    end

    RSpec.describe PaymentClient do
      it "pays" do
        PaymentClient.new.process
      end
    end
    """;
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Ruby, "payment_client_spec.rb", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "PaymentClient", null, SymbolKind.Type, 1, 5);
        AssertSymbol(extraction, "process", "PaymentClient", SymbolKind.Method, 2, 4);
        AssertTest(extraction, "pays", 8, TestFramework.Rspec);
        Assert.Contains(extraction.References, reference => reference.Name == "PaymentClient");
        Assert.Contains(extraction.References, reference => reference.Name == "process");
    }

    /// <summary>Extracts Scala declarations and ScalaTest examples.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsScalaDeclarationsAndTests()
    {
        var source = """
    import org.scalatest.funsuite.AnyFunSuite
    class PaymentSuite extends AnyFunSuite {
      def total(value: Int): Int = value
      test("pays") {
        total(1)
      }
    }
    object PaymentClient { val limit = 5 }
    """;
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Scala, "PaymentSuite.scala", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "PaymentSuite", null, SymbolKind.Type, 2, 7);
        AssertSymbol(extraction, "total", "PaymentSuite", SymbolKind.Method, 3, 3);
        AssertSymbol(extraction, "PaymentClient", null, SymbolKind.Type, 8, 8);
        AssertSymbol(extraction, "limit", "PaymentClient", SymbolKind.Field, 8, 8);
        AssertTest(extraction, "pays", 4, TestFramework.Scalatest);
        Assert.Contains(extraction.References, reference => reference.Name == "total");
    }

    /// <summary>Extracts Bash declarations and Bats tests.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsBashDeclarationsAndTests()
    {
        var source = """
    #!/usr/bin/env bats
    setup() {
      helper
    }
    @test "adds numbers" {
      add 1 2
    }

    helper() { echo ready; }
    function add { echo "$1"; }
    """;
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Bash, "math.bats", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "setup", null, SymbolKind.Function, 2, 4);
        AssertSymbol(extraction, "helper", null, SymbolKind.Function, 9, 9);
        AssertSymbol(extraction, "add", null, SymbolKind.Function, 10, 10);
        AssertTest(extraction, "adds numbers", 5, TestFramework.Bats);
        Assert.Contains(extraction.References, reference => reference.Name == "helper");
        Assert.Contains(extraction.References, reference => reference.Name == "add");
    }

    /// <summary>
    ///     Recognizes test declarations from other frameworks supported by the same grammar.
    /// </summary>
    /// <param name="language">The grammar language identifier.</param>
    /// <param name="path">The test file path.</param>
    /// <param name="source">The test file source.</param>
    /// <param name="name">The expected test declaration name.</param>
    /// <param name="framework">The expected test framework.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(SymbolLanguageIds.C, "test_payment.c", "#include <check.h>\nSTART_TEST(pays) { ck_assert(1); }\nEND_TEST", "pays", TestFramework.Check)]
    [InlineData(SymbolLanguageIds.Cpp, "payment_test.cpp", "#include <catch2/catch_test_macros.hpp>\nTEST_CASE(\"pays\") { REQUIRE(true); }",
        "pays", TestFramework.Catch2)]
    [InlineData(SymbolLanguageIds.Php, "tests/PaymentTest.php", "<?php\nit('pays', function () { expect(true)->toBeTrue(); });",
        "pays", TestFramework.Pest)]
    [InlineData(SymbolLanguageIds.Ruby, "payment_test.rb", "class PaymentTest < Minitest::Test\n  def test_pays; assert true; end\nend",
        "test_pays", TestFramework.Minitest)]
    public async Task ExtractAsync_RecognizesAdditionalTestFrameworks(
        string language, string path, string source, string name, TestFramework framework)
    {
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(language, path, source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        Assert.Single(extraction.TestDeclarations);
        AssertTest(extraction, name, 2, framework);
    }

    /// <summary>Extracts Kotlin declarations and recognizes JUnit and Kotest test cases.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsKotlinDeclarationsAndTests()
    {
        const string source = """
            import org.junit.jupiter.api.Test
            import io.kotest.core.spec.style.FunSpec
            import io.kotest.core.spec.style.ShouldSpec
            import io.kotest.core.spec.style.DescribeSpec
            import io.kotest.core.spec.style.StringSpec
            interface Gateway
            enum class Status { Paid }
            object Defaults {
                val limit = 10
            }
            class PaymentTests {
                @Test fun refunds() { refundPayment() }
            }
            class ChargeSpec : FunSpec({
                test("charges") { chargePayment() }
            })
            class RetrySpec : ShouldSpec({
                should("retry") { chargePayment() }
            })
            class ReceiptSpec : DescribeSpec({
                describe("payment receipts") {
                    it("reports a receipt") { chargePayment() }
                }
            })
            class DeclineSpec : StringSpec({
                "declines" { chargePayment() }
            })
            fun helper() { test("ordinary call") {} }
            """;
        ISymbolExtractor extractor = StructuralServiceFactory.CreateExtractor();
        var result = await extractor.ExtractAsync(SymbolLanguageIds.Kotlin, "PaymentTests.kt", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "Gateway", null, SymbolKind.Interface, 6, 6);
        AssertSymbol(extraction, "Status", null, SymbolKind.Type, 7, 7);
        AssertSymbol(extraction, "Defaults", null, SymbolKind.Type, 8, 10);
        AssertSymbol(extraction, "limit", "Defaults", SymbolKind.Property, 9, 9);
        AssertSymbol(extraction, "PaymentTests", null, SymbolKind.Type, 11, 13);
        AssertSymbol(extraction, "refunds", "PaymentTests", SymbolKind.Function, 12, 12);
        AssertTest(extraction, "refunds", 12, TestFramework.Junit);
        AssertTest(extraction, "charges", 15, TestFramework.Kotest);
        AssertTest(extraction, "retry", 18, TestFramework.Kotest);
        AssertTest(extraction, "reports a receipt", 22, TestFramework.Kotest);
        AssertTest(extraction, "declines", 26, TestFramework.Kotest);
        Assert.Equal(5, extraction.TestDeclarations.Count);
        Assert.Contains(extraction.References, reference => reference.Name == "FunSpec" && reference.Kind == SymbolReferenceKind.Imported);
        Assert.Contains(extraction.References, reference => reference.Name == "chargePayment" && reference.Kind == SymbolReferenceKind.Called);
    }

    /// <summary>Extracts F# declarations and test cases from attributes and Expecto calls.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsFSharpDeclarationsAndTests()
    {
        const string source = """
            namespace Billing
            open Xunit
            open NUnit.Framework
            open Expecto
            type Receipt = { Amount: int }
            type Status = Paid | Declined
            type Gateway() =
                member _.Charge(amount) = amount
            module PaymentTests =
                let limit = 10
                let charge amount = amount + limit
                [<Fact>]
                let refunds () = charge 5 |> ignore
                [<Theory>]
                let retries amount = charge amount |> ignore
                [<Test>]
                let pays () = charge 1 |> ignore
                [<TestCase(1)>]
                let accepts amount = charge amount |> ignore
                let cases =
                    testList "payments" [
                        testCase "charges" (fun _ -> charge 1 |> ignore)
                        test "declines" { return () }
                    ]
            """;
        ISymbolExtractor extractor = StructuralServiceFactory.CreateExtractor();
        var result = await extractor.ExtractAsync(SymbolLanguageIds.FSharp, "PaymentTests.fs", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "Billing", null, SymbolKind.Module, 1, 24);
        AssertSymbol(extraction, "Receipt", "Billing", SymbolKind.Type, 5, 5);
        AssertSymbol(extraction, "Status", "Billing", SymbolKind.Type, 6, 6);
        AssertSymbol(extraction, "Gateway", "Billing", SymbolKind.Type, 7, 8);
        AssertSymbol(extraction, "Charge", "Gateway", SymbolKind.Method, 8, 8);
        AssertSymbol(extraction, "PaymentTests", "Billing", SymbolKind.Module, 9, 24);
        AssertSymbol(extraction, "limit", "PaymentTests", SymbolKind.Field, 10, 10);
        AssertSymbol(extraction, "charge", "PaymentTests", SymbolKind.Function, 11, 11);
        AssertTest(extraction, "refunds", 13, TestFramework.Xunit);
        AssertTest(extraction, "retries", 15, TestFramework.Xunit);
        AssertTest(extraction, "pays", 17, TestFramework.Nunit);
        AssertTest(extraction, "accepts", 19, TestFramework.Nunit);
        AssertTest(extraction, "charges", 22, TestFramework.Expecto);
        AssertTest(extraction, "declines", 23, TestFramework.Expecto);
        Assert.Equal(6, extraction.TestDeclarations.Count);
        Assert.Contains(extraction.References, reference => reference.Name == "Expecto" && reference.Kind == SymbolReferenceKind.Imported);
        Assert.Contains(extraction.References, reference => reference.Name == "charge" && reference.Kind == SymbolReferenceKind.Called);
    }

    /// <summary>Extracts PowerShell declarations, command references, and Pester leaf cases.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsPowerShellDeclarationsAndTests()
    {
        const string source = """
            Import-Module -Name './Deployment.psm1'
            function Invoke-Deploy {
                Start-Deployment
            }
            filter Select-Target { $_ }
            class Target {}
            enum State { Ready }
            Describe "Deploy" {
                Context "when ready" {
                    It -Name "deploys" { Invoke-Deploy }
                }
            }
            """;
        ISymbolExtractor extractor = StructuralServiceFactory.CreateExtractor();
        var result = await extractor.ExtractAsync(SymbolLanguageIds.PowerShell, "Deploy.Tests.ps1", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "Invoke-Deploy", null, SymbolKind.Function, 2, 4);
        AssertSymbol(extraction, "Select-Target", null, SymbolKind.Function, 5, 5);
        AssertSymbol(extraction, "Target", null, SymbolKind.Type, 6, 6);
        AssertSymbol(extraction, "State", null, SymbolKind.Type, 7, 7);
        AssertTest(extraction, "deploys", 10, TestFramework.Pester);
        Assert.Single(extraction.TestDeclarations);
        Assert.Contains(extraction.References, reference => reference.Name == "Deployment" && reference.Kind == SymbolReferenceKind.Imported);
        Assert.Contains(extraction.References, reference => reference.Name == "Start-Deployment" && reference.Kind == SymbolReferenceKind.Called);

        var script = await extractor.ExtractAsync(SymbolLanguageIds.PowerShell, "Deploy.ps1", source, TestContext.Current.CancellationToken);
        Assert.True(script.IsSuccess);
        Assert.Empty(script.Data!.TestDeclarations);
    }

    /// <summary>Extracts Docker stages and environment and build argument keys.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsDockerfileDeclarations()
    {
        const string source = """
            ARG BASE=alpine:3.20
            FROM ${BASE} AS builder
            ENV FLAVOR=vanilla MODE=debug
            FROM builder AS release
            """;
        ISymbolExtractor extractor = StructuralServiceFactory.CreateExtractor();
        var result = await extractor.ExtractAsync(SymbolLanguageIds.Dockerfile, "Dockerfile", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "BASE", null, SymbolKind.Constant, 1, 1);
        AssertSymbol(extraction, "builder", null, SymbolKind.Module, 2, 2);
        AssertSymbol(extraction, "FLAVOR", null, SymbolKind.Constant, 3, 3);
        AssertSymbol(extraction, "MODE", null, SymbolKind.Constant, 3, 3);
        AssertSymbol(extraction, "release", null, SymbolKind.Module, 4, 4);
        Assert.Empty(extraction.TestDeclarations);
    }

    /// <summary>Extracts Protobuf declarations and references with service and message containers.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsProtobufDeclarations()
    {
        const string source = """
            syntax = "proto3";
            package billing.v1;
            import "shared/money.proto";
            message Payment {
              message Receipt {
                Money amount = 1;
              }
            }
            enum Status { STATUS_UNSPECIFIED = 0; }
            service Payments {
              rpc Charge (Payment) returns (Payment.Receipt);
            }
            """;
        ISymbolExtractor extractor = StructuralServiceFactory.CreateExtractor();
        var result = await extractor.ExtractAsync(SymbolLanguageIds.Protobuf, "payments.proto", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "billing.v1", null, SymbolKind.Module, 2, 2);
        AssertSymbol(extraction, "Payment", null, SymbolKind.Type, 4, 8);
        AssertSymbol(extraction, "Receipt", "Payment", SymbolKind.Type, 5, 7);
        AssertSymbol(extraction, "Status", null, SymbolKind.Type, 9, 9);
        AssertSymbol(extraction, "Payments", null, SymbolKind.Interface, 10, 12);
        AssertSymbol(extraction, "Charge", "Payments", SymbolKind.Method, 11, 11);
        Assert.Contains(extraction.References, reference => reference.Name == "money" && reference.Kind == SymbolReferenceKind.Imported);
        Assert.Contains(extraction.References, reference => reference.Name == "Money" && reference.Kind == SymbolReferenceKind.Identifier);
        Assert.Contains(extraction.References, reference => reference.Name == "Receipt" && reference.Kind == SymbolReferenceKind.Identifier);
        Assert.Empty(extraction.TestDeclarations);
    }

    /// <summary>Extracts GraphQL schema and operation declarations with root field containers.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsGraphQLDeclarations()
    {
        const string source = """
            scalar Money
            enum Status { PAID }
            interface Node { id: ID! }
            input PaymentInput { amount: Money! }
            type Payment implements Node { id: ID! status: Status }
            union SearchResult = Payment
            type Query { payment: Payment }
            type Mutation { charge(input: PaymentInput!): Payment }
            type Subscription { updates: Payment }
            query GetPayment { payment { ...PaymentFields } }
            mutation Charge($input: PaymentInput!) { charge(input: $input) { id } }
            subscription TrackPayment { updates { id } }
            fragment PaymentFields on Payment { id status }
            """;
        ISymbolExtractor extractor = StructuralServiceFactory.CreateExtractor();
        var result = await extractor.ExtractAsync(SymbolLanguageIds.GraphQL, "payments.graphql", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "Money", null, SymbolKind.Type, 1, 1);
        AssertSymbol(extraction, "Status", null, SymbolKind.Type, 2, 2);
        AssertSymbol(extraction, "Node", null, SymbolKind.Interface, 3, 3);
        AssertSymbol(extraction, "PaymentInput", null, SymbolKind.Type, 4, 4);
        AssertSymbol(extraction, "Payment", null, SymbolKind.Type, 5, 5);
        AssertSymbol(extraction, "SearchResult", null, SymbolKind.Type, 6, 6);
        AssertSymbol(extraction, "Query", null, SymbolKind.Type, 7, 7);
        AssertSymbol(extraction, "payment", "Query", SymbolKind.Method, 7, 7);
        AssertSymbol(extraction, "charge", "Mutation", SymbolKind.Method, 8, 8);
        AssertSymbol(extraction, "updates", "Subscription", SymbolKind.Method, 9, 9);
        AssertSymbol(extraction, "GetPayment", null, SymbolKind.Function, 10, 10);
        AssertSymbol(extraction, "Charge", null, SymbolKind.Function, 11, 11);
        AssertSymbol(extraction, "TrackPayment", null, SymbolKind.Function, 12, 12);
        AssertSymbol(extraction, "PaymentFields", null, SymbolKind.Function, 13, 13);
        Assert.DoesNotContain(extraction.Symbols, symbol => symbol.ContainerName == "Payment" && symbol.Kind == SymbolKind.Method);
        Assert.Contains(extraction.References, reference => reference.Name == "PaymentInput" && reference.Kind == SymbolReferenceKind.Identifier);
        Assert.Empty(extraction.TestDeclarations);
    }

    /// <summary>Extracts declarations from every Vue script block and ignores template markup.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsVueScriptsAndIgnoresTemplateMarkup()
    {
        var source = """
    <template><div>{{ templateOnly }}</div></template>
    <script lang="ts">
    export const legacyValue = 1;
    </script>
    <script setup lang="ts">
    function processPayment(): number { return legacyValue; }
    test('script call', () => processPayment());
    </script>
    """;
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Vue, "Payment.vue", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "legacyValue", null, SymbolKind.Constant, 3, 3);
        AssertSymbol(extraction, "processPayment", null, SymbolKind.Function, 6, 6);
        Assert.Empty(extraction.TestDeclarations);
        Assert.Contains(extraction.References, reference => reference.Name == "legacyValue");
        Assert.DoesNotContain(extraction.References, reference => reference.Name == "templateOnly");

        var templateResult = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(
                SymbolLanguageIds.Vue, "TemplateOnly.vue", "<template><p>{{ value }}</p></template>", TestContext.Current.CancellationToken);
        Assert.True(templateResult.IsSuccess);
        Assert.Empty(templateResult.Data!.Symbols);
        Assert.Empty(templateResult.Data.Diagnostics.SyntaxErrorSpans);
    }

    /// <summary>Extracts declarations from every Svelte script block and ignores template markup.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsSvelteScriptsAndIgnoresTemplateMarkup()
    {
        var source = """
    <script>
    export const legacyValue = 1;
    </script>
    <h1>{templateOnly}</h1>
    <script lang="ts">
    function processPayment(): number { return legacyValue; }
    test('script call', () => processPayment());
    </script>
    """;
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Svelte, "Payment.svelte", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "legacyValue", null, SymbolKind.Constant, 2, 2);
        AssertSymbol(extraction, "processPayment", null, SymbolKind.Function, 6, 6);
        Assert.Empty(extraction.TestDeclarations);
        Assert.Contains(extraction.References, reference => reference.Name == "legacyValue");
        Assert.DoesNotContain(extraction.References, reference => reference.Name == "templateOnly");
    }

    /// <summary>Extracts Astro frontmatter and scripts while ignoring template markup.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_ExtractsAstroFrontmatterAndScripts()
    {
        var source = """
    ---
    const frontmatterValue = 1;
    ---
    <script>
    export const scriptValue = frontmatterValue;
    </script>
    <script lang="ts">
    function processPayment(): number { return scriptValue; }
    test('script call', () => processPayment());
    </script>
    <div>{templateOnly}</div>
    """;
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(SymbolLanguageIds.Astro, "Payment.astro", source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        AssertSymbol(extraction, "frontmatterValue", null, SymbolKind.Constant, 2, 2);
        AssertSymbol(extraction, "scriptValue", null, SymbolKind.Constant, 5, 5);
        AssertSymbol(extraction, "processPayment", null, SymbolKind.Function, 8, 8);
        Assert.Empty(extraction.TestDeclarations);
        Assert.Contains(extraction.References, reference => reference.Name == "frontmatterValue");
        Assert.Contains(extraction.References, reference => reference.Name == "scriptValue");
        Assert.DoesNotContain(extraction.References, reference => reference.Name == "templateOnly");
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
    ///     Keeps clean declarations when a declaration in the same source file overlaps a syntax error.
    /// </summary>
    /// <param name="language">The grammar language identifier.</param>
    /// <param name="path">The source path.</param>
    /// <param name="source">The source with a malformed declaration and a clean declaration.</param>
    /// <param name="errorLine">The line containing malformed syntax.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Theory]
    [InlineData(SymbolLanguageIds.Java, "Payment.java", "class Broken { void broken() { int value = ; } }\nclass Clean {}", 1)]
    [InlineData(SymbolLanguageIds.C, "payment.c", "void broken(void) { int value = ; }\nvoid clean(void) {}", 1)]
    [InlineData(SymbolLanguageIds.Cpp, "payment.cc", "void broken() { int value = ; }\nvoid clean() {}", 1)]
    [InlineData(SymbolLanguageIds.Php, "payment.php", "<?php\nfunction broken() { $value = ; }\nfunction clean() {}", 2)]
    [InlineData(SymbolLanguageIds.Ruby, "payment.rb", "def broken\n  value = )\nend\ndef clean\nend", 2)]
    [InlineData(SymbolLanguageIds.Scala, "Payment.scala", "def broken(): Int = { val value = ) ; 1 }\ndef clean(): Int = 1", 1)]
    [InlineData(SymbolLanguageIds.Bash, "payment.sh", "broken() {\n  echo > ;\n}\nclean() { echo ok; }", 2)]
    [InlineData(SymbolLanguageIds.Kotlin, "Payment.kt", "fun broken() { val value = ) }\nfun clean() {}", 1)]
    [InlineData(SymbolLanguageIds.FSharp, "Payment.fs", "let broken () = (1 + )\nlet clean () = 1", 1)]
    [InlineData(SymbolLanguageIds.PowerShell, "Deploy.ps1", "function broken { $value = ) }\nfunction clean { 'ready' }", 1)]
    [InlineData(SymbolLanguageIds.Dockerfile, "Dockerfile", "FROM alpine AS clean\nFROM alpine AS broken extra\n", 2)]
    [InlineData(SymbolLanguageIds.Protobuf, "payment.proto", "message broken { string value = ; }\nmessage clean {}", 1)]
    [InlineData(SymbolLanguageIds.GraphQL, "payment.gql", "type broken { value: }\ntype clean { value: String }", 1)]
    public async Task ExtractAsync_ExcludesMalformedDeclarationsAndKeepsCleanDeclarations(
        string language, string path, string source, int errorLine)
    {
        var result = await StructuralServiceFactory.CreateExtractor()
            .ExtractAsync(language, path, source, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var extraction = result.Data!;
        var malformed = Assert.Single(extraction.Symbols, symbol => symbol.Name == "broken");
        Assert.True(malformed.HasSyntaxError);
        var clean = Assert.Single(extraction.VerifiedSymbols);
        Assert.Equal("clean", clean.Name, ignoreCase: true);
        Assert.DoesNotContain(extraction.VerifiedSymbols, symbol => symbol.Name == "broken");
        Assert.Equal(language == SymbolLanguageIds.Java ? 2 : 1, extraction.Diagnostics.SyntaxErrorSymbolCount);
        Assert.Contains(extraction.Diagnostics.SyntaxErrorSpans, span => span.Contains(errorLine));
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

    /// <summary>Returns a logged file-level skip for deeply nested Kotlin input past the parse budget.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task ExtractAsync_KotlinTimeoutReturnsLoggedFileLevelSkip()
    {
        var logger = new RecordingLogger<TreeSitterSymbolExtractor>();
        ISymbolExtractor extractor = StructuralServiceFactory.CreateExtractor(logger, TimeSpan.Zero);
        var source = "fun broken() { " + new string('(', 4_096) + "0";
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await extractor.ExtractAsync(SymbolLanguageIds.Kotlin, "Slow.kt", source, cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(SymbolErrorCode.ParseTimedOut, result.Errors[0].Code);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning
            && entry.Message.Contains(SymbolLanguageIds.Kotlin, StringComparison.Ordinal)
            && entry.Message.Contains(SymbolErrorCode.ParseTimedOut, StringComparison.Ordinal));

        ISymbolExtractor normalExtractor = StructuralServiceFactory.CreateExtractor();
        var next = await normalExtractor.ExtractAsync(SymbolLanguageIds.Kotlin, "Clean.kt", "fun clean() {}", cancellationToken);
        Assert.True(next.IsSuccess);
        AssertSymbol(next.Data!, "clean", null, SymbolKind.Function, 1, 1);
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
