import type { FakeFile } from "../Models/FakeFile";
import type { FakeFileSide } from "../Models/FakeFileSide";

function available(
  text: string,
  redactedLineCount = 0,
  exceededAnalysisBlobLimit = false,
): FakeFileSide {
  return {
    state: "available",
    text,
    redactedLineCount,
    exceededAnalysisBlobLimit,
  };
}

function without(
  state: FakeFileSide["state"],
  exceededAnalysisBlobLimit = false,
): FakeFileSide {
  return { state, text: null, redactedLineCount: 0, exceededAnalysisBlobLimit };
}

const catalogLineCount = 300;

function catalogText(withNewEntries: boolean): string {
  const lines = [
    "namespace Orders.Payments;",
    "",
    "public static class CurrencyCatalog",
    "{",
  ];
  for (let index = 1; index <= catalogLineCount; index++) {
    lines.push(`    public const string Code${index} = "C${index}";`);
  }
  if (withNewEntries) lines.push('    public const string Retry = "RETRY";');
  lines.push("}");
  return lines.join("\n");
}

const retryPolicyText = [
  "namespace Orders.Payments;",
  "",
  "public sealed class RetryPolicy",
  "{",
  "    private readonly int _maxAttempts;",
  "    private readonly TimeSpan _baseDelay;",
  "",
  "    public RetryPolicy(int maxAttempts, TimeSpan baseDelay)",
  "    {",
  "        _maxAttempts = maxAttempts;",
  "        _baseDelay = baseDelay;",
  "    }",
  "",
  "    public async Task<T> RunAsync<T>(Func<Task<T>> action, CancellationToken token)",
  "    {",
  "        for (var attempt = 1; ; attempt++)",
  "        {",
  "            try",
  "            {",
  "                return await action();",
  "            }",
  "            catch (GatewayTransientException) when (attempt < _maxAttempts)",
  "            {",
  "                await Task.Delay(_baseDelay * Math.Pow(2, attempt - 1), token);",
  "            }",
  "        }",
  "    }",
  "}",
].join("\n");

function captureServiceText(redacted: boolean): string {
  const lines = ["namespace Orders.Payments;", ""];
  lines.push("public sealed class PaymentCaptureService");
  lines.push("{");
  lines.push("    private readonly IPaymentGateway _gateway;");
  lines.push("    private readonly RetryPolicy _retry;");
  lines.push("");
  while (lines.length < 36) lines.push("    // ...");
  lines.push("");
  lines.push(
    "    public async Task<CaptureResult> CaptureAsync(Order order, CancellationToken token)",
  );
  lines.push("    {");
  lines.push(
    redacted
      ? "«redacted: secret assignment»"
      : '        var apiKey = "sk_live_example";',
  );
  lines.push("        var result = await _retry.RunAsync(");
  lines.push(
    "            () => _gateway.CaptureAsync(order.Id, order.Total), token);",
  );
  lines.push(
    "        return result.Succeeded ? CaptureResult.Ok : CaptureResult.Failed;",
  );
  lines.push("    }");
  lines.push("}");
  return lines.join("\n");
}

export const fakeFiles: readonly FakeFile[] = [
  {
    path: "src/Payments/RetryPolicy.cs",
    previousPath: null,
    status: "added",
    withheld: false,
    before: without("absent"),
    after: available(retryPolicyText),
    changedLines: [{ startLine: 1, endLine: 27 }],
  },
  {
    path: "src/Payments/PaymentCaptureService.cs",
    previousPath: null,
    status: "modified",
    withheld: false,
    before: available(captureServiceText(false).replace("_retry", "_unused")),
    after: available(captureServiceText(true), 1),
    changedLines: [{ startLine: 40, endLine: 46 }],
  },
  {
    path: "src/Payments/GatewayOptions.cs",
    previousPath: "src/Payments/PaymentOptions.cs",
    status: "renamed",
    withheld: false,
    before: available("public sealed record PaymentOptions(int Timeout);"),
    after: available(
      "public sealed record GatewayOptions(int Timeout, int MaxAttempts);",
    ),
    changedLines: [{ startLine: 1, endLine: 1 }],
  },
  {
    path: "src/Payments/LegacyGateway.cs",
    previousPath: null,
    status: "deleted",
    withheld: false,
    before: available("public sealed class LegacyGateway { }"),
    after: without("absent"),
    changedLines: [],
  },
  {
    path: ".env.production",
    previousPath: null,
    status: "added",
    withheld: true,
    before: without("withheld"),
    after: without("withheld"),
    changedLines: [],
  },
  {
    path: "assets/receipt-logo.png",
    previousPath: null,
    status: "modified",
    withheld: false,
    before: without("binary"),
    after: without("binary"),
    changedLines: [],
  },
  {
    path: "docs/exports/orders-dump.json",
    previousPath: null,
    status: "modified",
    withheld: false,
    before: without("tooLarge", true),
    after: without("tooLarge", true),
    changedLines: [],
  },
  {
    path: "src/Payments/CurrencyCatalog.cs",
    previousPath: null,
    status: "modified",
    withheld: false,
    before: available(catalogText(false)),
    after: available(catalogText(true), 0, true),
    changedLines: [{ startLine: 305, endLine: 305 }],
  },
  {
    path: "src/Payments/BatchImporter.cs",
    previousPath: null,
    status: "modified",
    withheld: false,
    before: available("public sealed class BatchImporter { }"),
    after: without("tooLarge"),
    changedLines: [],
  },
  {
    path: "src/Payments/Telemetry.cs",
    previousPath: null,
    status: "modified",
    withheld: false,
    before: available("public static class Telemetry { }"),
    after: without("unavailable"),
    changedLines: [],
  },
  {
    path: "src/Payments/IPaymentGateway.cs",
    previousPath: null,
    status: "unchanged",
    withheld: false,
    before: available(
      "public interface IPaymentGateway\n{\n    Task<GatewayResult> CaptureAsync(Guid orderId, decimal total);\n}",
    ),
    after: available(
      "public interface IPaymentGateway\n{\n    Task<GatewayResult> CaptureAsync(Guid orderId, decimal total);\n}",
    ),
    changedLines: [],
  },
];
