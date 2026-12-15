import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ReadingCitation } from "../../Analysis/Models/ReadingCitation";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ReadingLimitation } from "../../Analysis/Models/ReadingLimitation";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingRelatedTestFile } from "../../Analysis/Models/ReadingRelatedTestFile";
import type { ReadingRelatedTestLinkKind } from "../../Analysis/Models/ReadingRelatedTestLinkKind";
import type { ReadingReview } from "../../Analysis/Models/ReadingReview";
import type { ReadingReviewFailureReason } from "../../Analysis/Models/ReadingReviewFailureReason";
import type { ReadingStructure } from "../../Analysis/Models/ReadingStructure";
import type { ComparisonTarget } from "../../Comparisons/Models/ComparisonTarget";
import type { RepositoryDescriptor } from "../../Repositories/Models/RepositoryDescriptor";
import type { FakeScenario } from "../Models/FakeScenario";
import type { FakeHistoryRun } from "../Models/FakeHistoryRun";
import { classifyFakeChangedFileKind } from "./classifyFakeChangedFileKind";
import { fakeFiles } from "./fakeFileData";
import { emptyStructural, fakeRepository, fakeTargets } from "./fakeSampleData";
import {
  buildSyntheticScenario,
  syntheticPath,
} from "./syntheticScenarioBuilder";

const threeAreaTitles = [
  "Order intake validation",
  "Payment capture retries",
  "Receipt rendering",
];

const failureReasons: readonly ReadingReviewFailureReason[] = [
  "outputLimit",
  "emptyReply",
  "parseFailure",
  "timeout",
  "providerError",
];

const cleanReview: ReadingReview = {
  status: "ran",
  recommendation: "noDefectsFound",
  withheldCount: 0,
  failureReason: null,
};

function unrunReview(
  status: "notRun" | "tooLarge" | "failed",
  failureReason: ReadingReviewFailureReason | null,
): ReadingReview {
  return { status, recommendation: null, withheldCount: 0, failureReason };
}

const mixedFindings: readonly ReadingFinding[] = [
  {
    id: "finding-1",
    severity: "critical",
    title: "Capture can charge a customer twice",
    trigger: "A gateway timeout after the charge succeeds triggers a retry.",
    impact: "The retry sends a second charge with no idempotency key.",
    fix: "Send one idempotency key per order and reuse it on every retry.",
    areaId: "area-2",
  },
  {
    id: "finding-2",
    severity: "warning",
    title: "Validation errors are swallowed",
    trigger: "An order with a negative quantity reaches intake.",
    impact: "The order is dropped and the caller gets an empty success reply.",
    fix: "Return the validation errors to the caller.",
    areaId: "area-1",
  },
  {
    id: "finding-3",
    severity: "warning",
    title: "Retry delay is not capped",
    trigger: "More than ten consecutive gateway failures.",
    impact: "The doubling delay grows past the request timeout.",
    fix: "Cap the delay at a fixed maximum.",
    areaId: null,
  },
  {
    id: "finding-4",
    severity: "info",
    title: "Receipt logo path is hard coded",
    trigger: "The assets folder moves.",
    impact: "Receipts render without a logo.",
    fix: "Read the logo path from configuration.",
    areaId: "area-3",
  },
  {
    id: "finding-5",
    severity: "info",
    title: "Component names no longer match their folders",
    trigger: "Reading the change without the folder layout in mind.",
    impact: "Harder to navigate; no runtime effect.",
    fix: "Rename the components or move them.",
    areaId: null,
  },
];

const longTitle =
  "Reconcile ledger postings with settlement batches across currencies, rounding policies, and late adjustments";

const twentyAreaTitles = Array.from({ length: 20 }, (_, index) =>
  index % 5 === 3
    ? `${longTitle} (part ${index + 1})`
    : `Area ${index + 1} topic`,
);

const twentyAreaFindings: readonly ReadingFinding[] = [
  { ...mixedFindings[0]!, areaId: "area-4" },
  { ...mixedFindings[1]!, areaId: "area-9" },
  { ...mixedFindings[2]!, areaId: null },
  { ...mixedFindings[3]!, areaId: "area-9" },
  { ...mixedFindings[4]!, areaId: "area-20" },
];

const failedScenarios = Object.fromEntries(
  failureReasons.map((reason) => [
    `review-failed-${reason}`,
    buildSyntheticScenario({
      areaTitles: threeAreaTitles,
      changedFileCount: 7,
      coveredFileCount: 5,
      review: unrunReview("failed", reason),
    }),
  ]),
);

const codeViewAreas: readonly ReadingArea[] = [
  ((): ReadingArea => ({
    id: "area-retry",
    title: "Payment capture retries",
    summary: {
      claimId: "claim-area-retry-summary",
      text: "The retry policy is added to guard transient gateway failures.",
      trust: "derived",
      evidenceNodeIds: ["node-retry"],
    },
    shape: "walk",
    participants: [],
    relationships: [],
    orderedSteps: [
      {
        claimId: "claim-area-retry-step-1",
        text: "The capture service calls the retry policy with a redacted API key.",
        trust: "derived",
        evidenceNodeIds: ["node-capture-after"],
      },
      {
        claimId: "claim-area-retry-step-2",
        text: "Before the change, the capture service used a different field.",
        trust: "derived",
        evidenceNodeIds: ["node-capture-before"],
      },
      {
        claimId: "claim-area-retry-step-3",
        text: "The gateway interface defines the capture contract.",
        trust: "derived",
        evidenceNodeIds: ["node-gateway"],
      },
    ],
    purposes: [],
  }))(),
  ((): ReadingArea => ({
    id: "area-rename",
    title: "Gateway rename and legacy removal",
    summary: {
      claimId: "claim-area-rename-summary",
      text: "GatewayOptions replaces PaymentOptions, and LegacyGateway is deleted.",
      trust: "derived",
      evidenceNodeIds: ["node-gateway-options"],
    },
    shape: "purposeCards",
    participants: [],
    relationships: [],
    orderedSteps: [],
    purposes: [
      {
        claimId: "claim-area-rename-purpose-1",
        text: "PaymentOptions had only Timeout before the rename.",
        trust: "derived",
        evidenceNodeIds: ["node-payment-options"],
      },
      {
        claimId: "claim-area-rename-purpose-2",
        text: "LegacyGateway was removed because the new gateway covers its contract.",
        trust: "derived",
        evidenceNodeIds: ["node-legacy"],
      },
    ],
  }))(),
];

const codeViewEvidence: readonly ReadingEvidence[] = [
  {
    nodeId: "node-retry",
    path: "src/Payments/RetryPolicy.cs",
    side: "after",
    startLine: 15,
    endLine: 28,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: "public async Task<T> RunAsync<T>(Func<Task<T>> action, CancellationToken token)\n    {\n        for (var attempt = 1; ; attempt++)\n        {\n            try\n            {\n                return await action();\n            }\n            catch (GatewayTransientException) when (attempt < _maxAttempts)\n            {\n                await Task.Delay(_baseDelay * Math.Pow(2, attempt - 1), token);\n            }\n        }\n    }",
  },
  {
    nodeId: "node-capture-after",
    path: "src/Payments/PaymentCaptureService.cs",
    side: "after",
    startLine: 40,
    endLine: 46,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: "\u00abredacted: secret assignment\u00bb\n        var result = await _retry.RunAsync(\n            () => _gateway.CaptureAsync(order.Id, order.Total), token);\n        return result.Succeeded ? CaptureResult.Ok : CaptureResult.Failed;",
  },
  {
    nodeId: "node-capture-before",
    path: "src/Payments/PaymentCaptureService.cs",
    side: "before",
    startLine: 18,
    endLine: 21,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: "    // ...\n    // ...\n    // ...\n    // ...",
  },
  {
    nodeId: "node-gateway",
    path: "src/Payments/IPaymentGateway.cs",
    side: "after",
    startLine: 1,
    endLine: 4,
    isChangedFile: false,
    isRedacted: false,
    isTruncated: false,
    text: "public interface IPaymentGateway\n{\n    Task<GatewayResult> CaptureAsync(Guid orderId, decimal total);\n}",
  },
  {
    nodeId: "node-gateway-options",
    path: "src/Payments/GatewayOptions.cs",
    side: "after",
    startLine: 1,
    endLine: 1,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: "public sealed record GatewayOptions(int Timeout, int MaxAttempts);",
  },
  {
    nodeId: "node-payment-options",
    path: "src/Payments/PaymentOptions.cs",
    side: "before",
    startLine: 1,
    endLine: 1,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: "public sealed record PaymentOptions(int Timeout);",
  },
  {
    nodeId: "node-legacy",
    path: "src/Payments/LegacyGateway.cs",
    side: "before",
    startLine: 1,
    endLine: 1,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: "public sealed class LegacyGateway { }",
  },
];

const codeViewCitations: readonly ReadingCitation[] = [
  {
    claimId: "claim-area-retry-summary",
    nodeId: "node-retry",
    side: "after",
    path: "src/Payments/RetryPolicy.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
    startLine: 15,
    endLine: 28,
    focus: [{ nodeId: "node-retry", startLine: 17, endLine: 24 }],
    provenance: "derived",
  },
  {
    claimId: "claim-area-retry-step-1",
    nodeId: "node-capture-after",
    side: "after",
    path: "src/Payments/PaymentCaptureService.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123457",
    startLine: 40,
    endLine: 46,
    focus: [{ nodeId: "node-capture-after", startLine: 42, endLine: 45 }],
    provenance: "derived",
  },
  {
    claimId: "claim-area-retry-step-2",
    nodeId: "node-capture-before",
    side: "before",
    path: "src/Payments/PaymentCaptureService.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123458",
    startLine: 18,
    endLine: 21,
    focus: [{ nodeId: "node-capture-before", startLine: 18, endLine: 21 }],
    provenance: "derived",
  },
  {
    claimId: "claim-area-retry-step-3",
    nodeId: "node-gateway",
    side: "after",
    path: "src/Payments/IPaymentGateway.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123459",
    startLine: 1,
    endLine: 4,
    focus: [{ nodeId: "node-gateway", startLine: 3, endLine: 3 }],
    provenance: "derived",
  },
  {
    claimId: "claim-area-rename-summary",
    nodeId: "node-gateway-options",
    side: "after",
    path: "src/Payments/GatewayOptions.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123460",
    startLine: 1,
    endLine: 1,
    focus: [{ nodeId: "node-gateway-options", startLine: 1, endLine: 1 }],
    provenance: "derived",
  },
  {
    claimId: "claim-area-rename-purpose-1",
    nodeId: "node-payment-options",
    side: "before",
    path: "src/Payments/PaymentOptions.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123462",
    startLine: 1,
    endLine: 1,
    focus: [{ nodeId: "node-payment-options", startLine: 1, endLine: 1 }],
    provenance: "derived",
  },
  {
    claimId: "claim-area-rename-purpose-2",
    nodeId: "node-legacy",
    side: "before",
    path: "src/Payments/LegacyGateway.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123463",
    startLine: 1,
    endLine: 1,
    focus: [{ nodeId: "node-legacy", startLine: 1, endLine: 1 }],
    provenance: "derived",
  },
  {
    claimId: "finding:finding-retry-1",
    nodeId: "node-capture-after",
    side: "after",
    path: "src/Payments/PaymentCaptureService.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123464",
    startLine: 42,
    endLine: 46,
    focus: [{ nodeId: "node-capture-after", startLine: 42, endLine: 44 }],
    provenance: "derived",
  },
  {
    claimId: "finding:finding-global-1",
    nodeId: "node-retry",
    side: "after",
    path: "src/Payments/RetryPolicy.cs",
    objectId: "e5f60718293a4b5c6d7e8f901234567890123465",
    startLine: 23,
    endLine: 25,
    focus: [{ nodeId: "node-retry", startLine: 23, endLine: 25 }],
    provenance: "derived",
  },
];

const codeViewFindings: readonly ReadingFinding[] = [
  {
    id: "finding-retry-1",
    severity: "warning",
    title: "API key is redacted from the after-side evidence",
    trigger:
      "The capture service initialises the gateway with a hard-coded API key.",
    impact: "The key is visible in the diff but redacted in evidence.",
    fix: "Move the key to configuration.",
    areaId: "area-retry",
  },
  {
    id: "finding-global-1",
    severity: "critical",
    title: "Retry delay is unbounded",
    trigger: "More than ten consecutive gateway failures.",
    impact: "The doubling delay grows past the request timeout.",
    fix: "Cap the delay at a fixed maximum.",
    areaId: null,
  },
];

const codeViewLimitations: readonly ReadingLimitation[] = [
  {
    kind: "fileNotRead",
    path: "assets/receipt-logo.png",
    detail: "binary file",
  },
  {
    kind: "fileNotRead",
    path: "docs/exports/orders-dump.json",
    detail: "larger than the configured blob bound",
  },
  {
    kind: "fileNotRead",
    path: "src/Payments/CurrencyCatalog.cs",
    detail: "larger than the configured blob bound",
  },
  {
    kind: "fileNotRead",
    path: "src/Payments/BatchImporter.cs",
    detail: "larger than the configured blob bound",
  },
  {
    kind: "fileNotRead",
    path: "src/Payments/Telemetry.cs",
    detail: "source file unavailable",
  },
];

const codeViewReadingModel: ReadingModel = {
  thesis: {
    claimId: "claim-thesis",
    text: "Payments gains a retry policy, renames GatewayOptions, and removes LegacyGateway.",
    trust: "derived",
    evidenceNodeIds: ["node-retry"],
  },
  areas: codeViewAreas,
  citations: codeViewCitations,
  evidence: codeViewEvidence,
  limitations: codeViewLimitations,
  omissionSummaries: [
    {
      sourceKind: "fileNotRead",
      reason: "binary file",
      totalCount: 1,
      sampleCount: 1,
      resolvedSampleCount: 1,
    },
    {
      sourceKind: "fileNotRead",
      reason: "larger than the configured blob bound",
      totalCount: 3,
      sampleCount: 3,
      resolvedSampleCount: 3,
    },
    {
      sourceKind: "fileNotRead",
      reason: "source file unavailable",
      totalCount: 1,
      sampleCount: 1,
      resolvedSampleCount: 1,
    },
  ],
  assurances: [
    {
      kind: "checkerNotRun",
      detail: "Claim checking was not run.",
      claimId: null,
    },
    {
      kind: "buildNotExecuted",
      detail: "The build was not executed by ChangeLens.",
      claimId: null,
    },
    {
      kind: "testsNotExecuted",
      detail: "Tests were not executed by ChangeLens.",
      claimId: null,
    },
  ],
  findings: codeViewFindings,
  review: {
    status: "ran",
    recommendation: "defectsToFix",
    withheldCount: 1,
    failureReason: null,
  },
  structural: emptyStructural,
};

const codeViewChangedFiles: readonly AnalysisChangedFile[] = fakeFiles
  .filter((file) => file.status !== "unchanged")
  .map((file) => ({
    path: file.path,
    previousPath: file.previousPath,
    status: file.status as Exclude<
      (typeof fakeFiles)[number]["status"],
      "unchanged"
    >,
    withheld: file.withheld,
    kind: classifyFakeChangedFileKind(file.path),
  }));

const longDeepPathA =
  "services/billing/reconciliation/international/multi-currency-settlement/handlers/InternationalSettlementBatchReconciliationCommandHandler.cs";
const longDeepPathB =
  "services/billing/reconciliation/international/multi-currency-settlement/policies/CrossBorderCurrencyRoundingAndFxSpreadCalculationPolicy.cs";
const longDeepUnexplainedPath =
  "services/billing/reconciliation/international/multi-currency-settlement/migrations/20261204080000_AddMultiCurrencySettlementAdjustmentLedgerIndexes.cs";

const longPathsAndNamesScenario: FakeScenario = {
  completionState: "completed",
  readingModel: {
    thesis: {
      claimId: "claim-long-thesis",
      text: "Reconciles multi-currency international settlement batches with cross-border foreign-exchange spread rounding policies and idempotent retry checkpoints across downstream ledger writers.",
      trust: "derived",
      evidenceNodeIds: ["node-long-a"],
    },
    areas: [
      {
        id: "area-long-1",
        title:
          "International multi-currency settlement batch reconciliation and cross-border FX spread rounding orchestration",
        summary: {
          claimId: "claim-long-area-1",
          text: "InternationalSettlementBatchReconciliationCommandHandler delegates currency rounding to CrossBorderCurrencyRoundingAndFxSpreadCalculationPolicy before persisting ledger entries.",
          trust: "derived",
          evidenceNodeIds: ["node-long-a", "node-long-b"],
        },
        shape: "walk",
        participants: [
          {
            id: "participant-long-handler",
            name: "InternationalSettlementBatchReconciliationCommandHandler",
            role: "Coordinates batch reconciliation and settlement ledger writes",
            changed: true,
            evidenceNodeIds: ["node-long-a"],
          },
          {
            id: "participant-long-policy",
            name: "CrossBorderCurrencyRoundingAndFxSpreadCalculationPolicy",
            role: "Applies currency-specific banker's rounding and FX spread bounds",
            changed: true,
            evidenceNodeIds: ["node-long-b"],
          },
        ],
        relationships: [
          {
            claimId: "claim-long-rel-1",
            id: "relationship-long-1",
            fromParticipantId: "participant-long-handler",
            toParticipantId: "participant-long-policy",
            kind: "calls",
            explanation:
              "InternationalSettlementBatchReconciliationCommandHandler computes each settlement adjustment through CrossBorderCurrencyRoundingAndFxSpreadCalculationPolicy.",
            trust: "derived",
            evidenceNodeIds: ["node-long-a", "node-long-b"],
          },
        ],
        orderedSteps: [
          {
            claimId: "claim-long-step-1",
            text: "Normalize incoming settlement lines and enforce idempotency keys before applying FX rounding.",
            trust: "derived",
            evidenceNodeIds: ["node-long-a"],
          },
          {
            claimId: "claim-long-step-2",
            text: "Calculate the spread-adjusted minor units using the currency precision table.",
            trust: "derived",
            evidenceNodeIds: ["node-long-b"],
          },
        ],
        purposes: [
          {
            claimId: "claim-long-purpose-1",
            text: "Prevent sub-cent rounding drift across multi-currency settlement batches.",
            trust: "derived",
            evidenceNodeIds: ["node-long-b"],
          },
        ],
      },
    ],
    citations: [
      {
        claimId: "claim-long-thesis",
        nodeId: "node-long-a",
        side: "after",
        path: longDeepPathA,
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 10,
        endLine: 15,
        focus: [{ nodeId: "node-long-a", startLine: 12, endLine: 14 }],
        provenance: "derived",
      },
      {
        claimId: "claim-long-area-1",
        nodeId: "node-long-a",
        side: "after",
        path: longDeepPathA,
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 10,
        endLine: 15,
        focus: [{ nodeId: "node-long-a", startLine: 12, endLine: 14 }],
        provenance: "derived",
      },
      {
        claimId: "claim-long-step-1",
        nodeId: "node-long-a",
        side: "after",
        path: longDeepPathA,
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 10,
        endLine: 15,
        focus: [{ nodeId: "node-long-a", startLine: 11, endLine: 13 }],
        provenance: "derived",
      },
      {
        claimId: "claim-long-step-2",
        nodeId: "node-long-b",
        side: "after",
        path: longDeepPathB,
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 18,
        endLine: 22,
        focus: [{ nodeId: "node-long-b", startLine: 19, endLine: 21 }],
        provenance: "derived",
      },
      {
        claimId: "claim-long-purpose-1",
        nodeId: "node-long-b",
        side: "after",
        path: longDeepPathB,
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 18,
        endLine: 22,
        focus: [],
        provenance: "derived",
      },
      {
        claimId: "finding:finding-long-1",
        nodeId: "node-long-b",
        side: "after",
        path: longDeepPathB,
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 18,
        endLine: 22,
        focus: [{ nodeId: "node-long-b", startLine: 20, endLine: 20 }],
        provenance: "derived",
      },
    ],
    evidence: [
      {
        nodeId: "node-long-a",
        path: longDeepPathA,
        side: "after",
        startLine: 10,
        endLine: 15,
        isChangedFile: true,
        isRedacted: false,
        isTruncated: false,
        text: [
          "public sealed class InternationalSettlementBatchReconciliationCommandHandler",
          "{",
          "    public SettlementResult Handle(SettlementBatchCommand command)",
          "        => policy.ApplyRounding(command.Lines, command.TargetCurrencyCode);",
          "}",
          "",
        ].join("\n"),
      },
      {
        nodeId: "node-long-b",
        path: longDeepPathB,
        side: "after",
        startLine: 18,
        endLine: 22,
        isChangedFile: true,
        isRedacted: false,
        isTruncated: false,
        text: [
          "public SettlementResult ApplyRounding(IReadOnlyList<Line> lines, string currencyCode)",
          "{",
          "    var precision = currencyPrecisions[currencyCode];",
          "    return SettlementResult.FromRounded(lines, precision);",
          "}",
        ].join("\n"),
      },
    ],
    limitations: [],
    omissionSummaries: [],
    assurances: [
      {
        kind: "checkerNotRun",
        detail: "Claim checking was not run.",
        claimId: null,
      },
      {
        kind: "buildNotExecuted",
        detail: "The build was not executed by ChangeLens.",
        claimId: null,
      },
      {
        kind: "testsNotExecuted",
        detail: "Tests were not executed by ChangeLens.",
        claimId: null,
      },
    ],
    findings: [
      {
        id: "finding-long-1",
        severity: "warning",
        title:
          "Unrecognized ISO-4217 currency code throws KeyNotFoundException during batch settlement reconciliation",
        trigger:
          "A settlement batch arrives with a newly added currency code absent from currencyPrecisions.",
        impact:
          "The entire settlement batch fails instead of rejecting the single invalid currency line.",
        fix: "Use TryGetValue and return a validation failure naming the unsupported currency code.",
        areaId: "area-long-1",
      },
    ],
    review: {
      status: "ran",
      recommendation: "issuesWorthAddressing",
      withheldCount: 0,
      failureReason: null,
    },
    structural: emptyStructural,
  },
  changedFiles: [
    {
      path: longDeepPathA,
      previousPath: null,
      status: "modified",
      withheld: false,
      kind: classifyFakeChangedFileKind(longDeepPathA),
    },
    {
      path: longDeepPathB,
      previousPath: null,
      status: "added",
      withheld: false,
      kind: classifyFakeChangedFileKind(longDeepPathB),
    },
    {
      path: longDeepUnexplainedPath,
      previousPath: null,
      status: "added",
      withheld: false,
      kind: classifyFakeChangedFileKind(longDeepUnexplainedPath),
    },
  ],
  facts: [
    { kind: "changedFilesCaptured", count: 3, detail: null },
    { kind: "correspondenceCandidates", count: 12, detail: null },
    { kind: "disclosedEvidenceNodes", count: 2, detail: null },
    { kind: "validationRemovals", count: 0, detail: null },
  ],
  validationRemovals: [],
  changeContextProvided: false,
};

const zeroAreasScenario: FakeScenario = {
  completionState: "completedWithLimitations",
  readingModel: {
    thesis: {
      claimId: "claim-zero-thesis",
      text: "Only binary and excluded files changed, leaving no behavioral areas to narrate.",
      trust: "derived",
      evidenceNodeIds: ["node-zero-1"],
    },
    areas: [],
    citations: [
      {
        claimId: "claim-zero-thesis",
        nodeId: "node-zero-1",
        side: "after",
        path: "scripts/release.sh",
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 1,
        endLine: 3,
        focus: [{ nodeId: "node-zero-1", startLine: 2, endLine: 2 }],
        provenance: "derived",
      },
      {
        claimId: "finding:finding-zero-1",
        nodeId: "node-zero-1",
        side: "after",
        path: "scripts/release.sh",
        objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
        startLine: 1,
        endLine: 3,
        focus: [{ nodeId: "node-zero-1", startLine: 2, endLine: 2 }],
        provenance: "derived",
      },
    ],
    evidence: [
      {
        nodeId: "node-zero-1",
        path: "scripts/release.sh",
        side: "after",
        startLine: 1,
        endLine: 3,
        isChangedFile: true,
        isRedacted: false,
        isTruncated: false,
        text: ["#!/usr/bin/env bash", "rm -rf $BUILD_DIR/*", ""].join("\n"),
      },
    ],
    limitations: [
      {
        kind: "fileNotRead",
        path: "assets/logo.png",
        detail: "binary content",
      },
      {
        kind: "fileNotQuoted",
        path: ".env.production",
        detail: "excluded by the evidence policy",
      },
    ],
    omissionSummaries: [
      {
        sourceKind: "fileNotRead",
        reason: "binary content",
        totalCount: 1,
        sampleCount: 1,
        resolvedSampleCount: 1,
      },
      {
        sourceKind: "policyExcluded",
        reason: "excluded by the evidence policy",
        totalCount: 1,
        sampleCount: 1,
        resolvedSampleCount: 1,
      },
    ],
    assurances: [
      {
        kind: "checkerNotRun",
        detail: "Claim checking was not run.",
        claimId: null,
      },
      {
        kind: "buildNotExecuted",
        detail: "The build was not executed by ChangeLens.",
        claimId: null,
      },
      {
        kind: "testsNotExecuted",
        detail: "Tests were not executed by ChangeLens.",
        claimId: null,
      },
    ],
    findings: [
      {
        id: "finding-zero-1",
        severity: "critical",
        title: "Unquoted BUILD_DIR expansion can remove root files",
        trigger: "Running release.sh when BUILD_DIR is unset or empty.",
        impact: "rm -rf /* runs against the host filesystem.",
        fix: 'Guard BUILD_DIR with : "${BUILD_DIR:?BUILD_DIR is required}" and quote the path.',
        areaId: null,
      },
    ],
    review: {
      status: "ran",
      recommendation: "defectsToFix",
      withheldCount: 0,
      failureReason: null,
    },
    structural: emptyStructural,
  },
  changedFiles: [
    {
      path: "scripts/release.sh",
      previousPath: null,
      status: "modified",
      withheld: false,
      kind: classifyFakeChangedFileKind("scripts/release.sh"),
    },
    {
      path: "assets/logo.png",
      previousPath: null,
      status: "modified",
      withheld: false,
      kind: classifyFakeChangedFileKind("assets/logo.png"),
    },
    {
      path: ".env.production",
      previousPath: null,
      status: "modified",
      withheld: true,
      kind: classifyFakeChangedFileKind(".env.production"),
    },
  ],
  facts: [
    { kind: "changedFilesCaptured", count: 3, detail: null },
    { kind: "correspondenceCandidates", count: 0, detail: null },
    { kind: "disclosedEvidenceNodes", count: 1, detail: null },
    { kind: "validationRemovals", count: 0, detail: null },
  ],
  validationRemovals: [],
  changeContextProvided: false,
};

function buildCheckerRanScenario(): FakeScenario {
  const base = buildSyntheticScenario({
    areaTitles: ["Order intake validation", "Payment capture retries"],
    changedFileCount: 4,
    coveredFileCount: 4,
    review: cleanReview,
    changeContextProvided: true,
  });
  const areas = base.readingModel.areas.map((area, areaIndex) => ({
    ...area,
    summary:
      area.summary === null
        ? null
        : {
            ...area.summary,
            trust:
              areaIndex === 0 ? ("checked" as const) : ("unchecked" as const),
          },
    orderedSteps: area.orderedSteps.map((step, stepIndex) => ({
      ...step,
      trust: stepIndex === 0 ? ("checked" as const) : ("unchecked" as const),
    })),
  }));
  return {
    ...base,
    readingModel: {
      ...base.readingModel,
      thesis:
        base.readingModel.thesis === null
          ? null
          : { ...base.readingModel.thesis, trust: "checked" },
      areas,
      assurances: base.readingModel.assurances.filter(
        (item) => item.kind !== "checkerNotRun",
      ),
    },
  };
}

const syntheticObjectId = "e5f60718293a4b5c6d7e8f901234567890123456";

function csharpRelatedTestFile(
  path: string,
  areaIds: readonly string[],
  linkedChangedPaths: readonly string[],
  linkedSymbols: readonly string[],
  linkKinds: readonly ReadingRelatedTestLinkKind[],
  caseNames: readonly string[],
): ReadingRelatedTestFile {
  return {
    path,
    objectId: syntheticObjectId,
    language: "csharp",
    testFramework: "xUnit",
    linkKinds,
    linkedChangedPaths,
    linkedSymbols,
    areaIds,
    testCases: caseNames.map((name, index) => ({
      name,
      line: 6 + index * 8,
    })),
  };
}

function codeStructural(
  files: readonly ReadingRelatedTestFile[],
  overrides: Partial<ReadingStructure> = {},
): ReadingStructure {
  return {
    status: "analyzed",
    unsupportedChangedFileCount: 0,
    repositoryProfile: {
      ecosystems: [
        {
          name: "C#",
          runtimes: [".NET 10"],
          manifestPaths: ["src/Feature1/Feature1.csproj"],
          frameworks: [],
          testFrameworks: ["xUnit"],
          notablePackages: [],
        },
      ],
      markers: ["global.json"],
    },
    citationSymbols: [],
    relatedTests: {
      totalLinkedFiles: files.length,
      totalLinkedCases: files.reduce(
        (total, file) => total + file.testCases.length,
        0,
      ),
      truncated: false,
      files,
    },
    ...overrides,
  };
}

function withStructural(
  scenario: FakeScenario,
  structural: ReadingStructure,
): FakeScenario {
  return {
    ...scenario,
    readingModel: { ...scenario.readingModel, structural },
  };
}

const cleanRelatedTests = [
  csharpRelatedTestFile(
    "src/Feature1/Component1Tests.cs",
    ["area-1"],
    ["src/Feature1/Component1.cs"],
    ["Component1.Run"],
    ["changed", "symbolReference"],
    ["RunAddsOne", "RunRejectsNull"],
  ),
  csharpRelatedTestFile(
    "src/Feature2/Component2Tests.cs",
    ["area-2"],
    ["src/Feature2/Component2.cs"],
    ["Component2.Run"],
    ["symbolReference", "filenameMatch"],
    ["RunIsIdempotent", "RunKeepsHistory"],
  ),
];

function polyglotRelatedTestFile(
  path: string,
  language: ReadingRelatedTestFile["language"],
  testFramework: ReadingRelatedTestFile["testFramework"],
): ReadingRelatedTestFile {
  return {
    path,
    objectId: syntheticObjectId,
    language,
    testFramework,
    linkKinds: ["symbolReference"],
    linkedChangedPaths: [syntheticPath(0)],
    linkedSymbols: ["Component1.Run"],
    areaIds: ["area-1"],
    testCases: [{ name: "rejectsEmptyName", line: 12 }],
  };
}

const polyglotRelatedTests: readonly ReadingRelatedTestFile[] = [
  polyglotRelatedTestFile("tests/java/NameTest.java", "java", "JUnit"),
  polyglotRelatedTestFile("tests/kotlin/NameTest.kt", "kotlin", "Kotest"),
  polyglotRelatedTestFile("tests/cpp/NameTest.cpp", "cpp", "GoogleTest"),
  polyglotRelatedTestFile("tests/ruby/name_test.rb", "ruby", "RSpec"),
  polyglotRelatedTestFile(
    "tests/powershell/Name.Tests.ps1",
    "powershell",
    "Pester",
  ),
];

const cleanWithTests: FakeScenario = withStructural(
  buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: cleanReview,
  }),
  codeStructural(cleanRelatedTests),
);

const unsupportedStructural: ReadingStructure = {
  ...codeStructural([]),
  status: "noSupportedLanguages",
  unsupportedChangedFileCount: 3,
  repositoryProfile: {
    ecosystems: [],
    markers: ["web/index.html"],
  },
};

const partialLanguagesStructural = codeStructural(
  [
    csharpRelatedTestFile(
      "src/Feature1/Component1Tests.cs",
      ["area-1"],
      ["src/Feature1/Component1.cs"],
      ["Component1.Run"],
      ["symbolReference"],
      ["RunAddsOne"],
    ),
    csharpRelatedTestFile(
      "tests/unowned/Feature5Tests.cs",
      [],
      ["src/Feature5/Component5.cs"],
      [],
      ["filenameMatch"],
      ["RunsIndependently"],
    ),
  ],
  {
    status: "partialLanguages",
    unsupportedChangedFileCount: 2,
    repositoryProfile: {
      ecosystems: [
        {
          name: "C#",
          runtimes: [".NET 10"],
          manifestPaths: ["src/Feature1/Feature1.csproj"],
          frameworks: [],
          testFrameworks: ["xUnit"],
          notablePackages: [],
        },
        {
          name: "Python",
          runtimes: ["Python 3.13"],
          manifestPaths: ["tools/pyproject.toml"],
          frameworks: [],
          testFrameworks: ["pytest"],
          notablePackages: [],
        },
      ],
      markers: ["global.json", "tools/pyproject.toml"],
    },
  },
);

const truncatedStructural = codeStructural(cleanRelatedTests, {
  relatedTests: {
    totalLinkedFiles: 12,
    totalLinkedCases: 48,
    truncated: true,
    files: cleanRelatedTests,
  },
});

const unexplainedOnlyStructural = codeStructural([
  csharpRelatedTestFile(
    "tests/unowned/Component5Tests.cs",
    [],
    ["src/Feature5/Component5.cs"],
    [],
    ["filenameMatch"],
    ["RunsIndependently", "RejectsUnknownInput"],
  ),
]);

const f9Area: ReadingArea = {
  id: "area-f9-citations",
  title: "Cited files that cannot be read",
  summary: {
    claimId: "claim-f9-summary",
    text: "The area cites a withheld environment file, a binary image, and an oversized JSON export.",
    trust: "derived",
    evidenceNodeIds: ["node-f9-withheld", "node-f9-binary", "node-f9-large"],
  },
  shape: "walk",
  participants: [],
  relationships: [],
  orderedSteps: [
    {
      claimId: "claim-f9-withheld-step",
      text: "The release environment file is withheld by the path policy.",
      trust: "derived",
      evidenceNodeIds: ["node-f9-withheld"],
    },
    {
      claimId: "claim-f9-binary-step",
      text: "The receipt logo is binary and has no source lines to show.",
      trust: "derived",
      evidenceNodeIds: ["node-f9-binary"],
    },
    {
      claimId: "claim-f9-large-step",
      text: "The exported orders dump exceeds the analysis blob bound.",
      trust: "derived",
      evidenceNodeIds: ["node-f9-large"],
    },
  ],
  purposes: [],
};

const f9Evidence: readonly ReadingEvidence[] = [
  {
    nodeId: "node-f9-withheld",
    path: ".env.production",
    side: "after",
    startLine: 1,
    endLine: 2,
    isChangedFile: true,
    isRedacted: true,
    isTruncated: false,
    text: "«redacted: secret assignment»\nLOG_LEVEL=info",
  },
  {
    nodeId: "node-f9-binary",
    path: "assets/receipt-logo.png",
    side: "after",
    startLine: 1,
    endLine: 1,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: "«binary content omitted»",
  },
  {
    nodeId: "node-f9-large",
    path: "docs/exports/orders-dump.json",
    side: "after",
    startLine: 1,
    endLine: 2,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: true,
    text: '{"orders":[\n  {"id":"ord-1","total":42.5}',
  },
];

const f9Citation = (
  claimId: string,
  nodeId: string,
  path: string,
): ReadingCitation => ({
  claimId,
  nodeId,
  side: "after",
  path,
  objectId: syntheticObjectId,
  startLine: 1,
  endLine: 2,
  focus: [],
  provenance: "derived",
});

const f9ReadingModel: ReadingModel = {
  thesis: {
    claimId: "claim-f9-thesis",
    text: "Three cited files are withheld, binary, or too large for the code view.",
    trust: "derived",
    evidenceNodeIds: ["node-f9-withheld"],
  },
  areas: [f9Area],
  citations: [
    f9Citation("claim-f9-thesis", "node-f9-withheld", ".env.production"),
    f9Citation("claim-f9-summary", "node-f9-withheld", ".env.production"),
    f9Citation("claim-f9-summary", "node-f9-binary", "assets/receipt-logo.png"),
    f9Citation(
      "claim-f9-summary",
      "node-f9-large",
      "docs/exports/orders-dump.json",
    ),
    f9Citation("claim-f9-withheld-step", "node-f9-withheld", ".env.production"),
    f9Citation(
      "claim-f9-binary-step",
      "node-f9-binary",
      "assets/receipt-logo.png",
    ),
    f9Citation(
      "claim-f9-large-step",
      "node-f9-large",
      "docs/exports/orders-dump.json",
    ),
  ],
  evidence: f9Evidence,
  limitations: [
    {
      kind: "fileNotRead",
      path: "assets/receipt-logo.png",
      detail: "binary file",
    },
    {
      kind: "fileNotRead",
      path: "docs/exports/orders-dump.json",
      detail: "larger than the configured blob bound",
    },
  ],
  omissionSummaries: [
    {
      sourceKind: "fileNotRead",
      reason: "binary file",
      totalCount: 1,
      sampleCount: 1,
      resolvedSampleCount: 1,
    },
    {
      sourceKind: "fileNotRead",
      reason: "larger than the configured blob bound",
      totalCount: 1,
      sampleCount: 1,
      resolvedSampleCount: 1,
    },
  ],
  assurances: [
    {
      kind: "checkerNotRun",
      detail: "Claim checking was not run.",
      claimId: null,
    },
    {
      kind: "buildNotExecuted",
      detail: "The build was not executed by ChangeLens.",
      claimId: null,
    },
    {
      kind: "testsNotExecuted",
      detail: "Tests were not executed by ChangeLens.",
      claimId: null,
    },
  ],
  findings: [],
  review: {
    status: "ran",
    recommendation: "issuesWorthAddressing",
    withheldCount: 0,
    failureReason: null,
  },
  structural: {
    ...codeStructural([]),
    status: "partialLanguages",
    unsupportedChangedFileCount: 3,
    repositoryProfile: {
      ecosystems: [
        {
          name: "C#",
          runtimes: [".NET 10"],
          manifestPaths: ["src/Payments/Payments.csproj"],
          frameworks: [],
          testFrameworks: ["xUnit"],
          notablePackages: [],
        },
      ],
      markers: ["global.json"],
    },
  },
};

const f9CitedUnavailableScenario: FakeScenario = {
  completionState: "completedWithLimitations",
  readingModel: f9ReadingModel,
  changedFiles: [
    {
      path: ".env.production",
      previousPath: null,
      status: "added",
      withheld: true,
      kind: classifyFakeChangedFileKind(".env.production"),
    },
    {
      path: "assets/receipt-logo.png",
      previousPath: null,
      status: "modified",
      withheld: false,
      kind: classifyFakeChangedFileKind("assets/receipt-logo.png"),
    },
    {
      path: "docs/exports/orders-dump.json",
      previousPath: null,
      status: "modified",
      withheld: false,
      kind: classifyFakeChangedFileKind("docs/exports/orders-dump.json"),
    },
  ],
  facts: [
    { kind: "changedFilesCaptured", count: 3, detail: null },
    {
      kind: "repositoryStackDetected",
      count: 1,
      detail: "C# (.NET 10) · xUnit",
    },
    { kind: "changedSymbolsExtracted", count: 0, detail: "0 declarations" },
    { kind: "correspondenceCandidates", count: 0, detail: null },
    {
      kind: "relatedTestsLinked",
      count: 0,
      detail: "0 tests across 0 files (static)",
    },
    { kind: "disclosedEvidenceNodes", count: 3, detail: null },
    { kind: "validationRemovals", count: 0, detail: null },
  ],
  validationRemovals: [],
  changeContextProvided: false,
};

const sourceBranchTarget: ComparisonTarget = {
  kind: "remoteTracking",
  name: "origin/alice/token-refresh",
  fullName: "refs/remotes/origin/alice/token-refresh",
  revision: "9a8b7c6d5e4f30211234567890abcdef12345678",
};

const sourceBranchRepository: RepositoryDescriptor = fakeRepository;

const sourceBranchScenario: FakeScenario = {
  ...buildSyntheticScenario({
    areaTitles: ["Token refresh retries", "Session expiry handling"],
    changedFileCount: 4,
    coveredFileCount: 4,
    review: cleanReview,
  }),
  repository: sourceBranchRepository,
  targets: [...fakeTargets, sourceBranchTarget],
  source: sourceBranchTarget,
};

const sourceBranchStaleScenario: FakeScenario = {
  ...sourceBranchScenario,
  movedSourceRevision: "0f1e2d3c4b5a69788796a5b4c3d2e1f00a1b2c3d",
};

const historyRepository: RepositoryDescriptor = {
  ...fakeRepository,
  name: "orders-history",
  canonicalPath: "/Users/demo/projects/orders-history",
};

const historyEmptyRepository: RepositoryDescriptor = {
  ...fakeRepository,
  name: "orders-empty",
  canonicalPath: "/Users/demo/projects/orders-empty",
};

const historyNow = Date.now();
const historyMinute = 60_000;

const historyMainTarget: ComparisonTarget = fakeTargets[0]!;
const historyOriginTarget: ComparisonTarget = fakeTargets[1]!;
const historyReleaseTarget: ComparisonTarget = fakeTargets[2]!;
const historyCheckedOutTarget: ComparisonTarget = fakeTargets[3]!;

const historyRuns: readonly FakeHistoryRun[] = [
  {
    runId: "fake-history-7",
    requestedAt: historyNow - 20 * historyMinute,
    terminalAt: historyNow - 19 * historyMinute,
    state: "completed",
    target: historyMainTarget,
    freshness: "current",
    findingCounts: { critical: 0, warning: 2, question: 1 },
    excludedUncommittedTotal: 0,
  },
  {
    runId: "fake-history-6",
    requestedAt: historyNow - 55 * historyMinute,
    terminalAt: historyNow - 53 * historyMinute,
    state: "completedWithLimitations",
    target: historyOriginTarget,
    source: sourceBranchTarget,
    freshness: "stale",
    findingCounts: { critical: 1, warning: 0, question: 0 },
    excludedUncommittedTotal: 3,
  },
  {
    runId: "fake-history-5",
    requestedAt: historyNow - 3 * 60 * historyMinute,
    terminalAt: historyNow - 3 * 60 * historyMinute + 4 * historyMinute,
    state: "failed",
    target: historyMainTarget,
    freshness: "current",
    failureCode: "analysis.providerUnavailable",
    excludedUncommittedTotal: 1,
  },
  {
    runId: "fake-history-4",
    requestedAt: historyNow - 9 * 60 * historyMinute,
    terminalAt: historyNow - 9 * 60 * historyMinute + 2 * historyMinute,
    state: "cancelled",
    target: historyReleaseTarget,
    freshness: "unknown",
    excludedUncommittedTotal: 0,
  },
  {
    runId: "fake-history-3",
    requestedAt: historyNow - 26 * 60 * historyMinute,
    terminalAt: historyNow - 26 * 60 * historyMinute + 6 * historyMinute,
    state: "interrupted",
    target: historyOriginTarget,
    freshness: "unknown",
    excludedUncommittedTotal: 2,
  },
  {
    runId: "fake-history-2",
    requestedAt: historyNow - 4 * 24 * 60 * historyMinute,
    terminalAt: historyNow - 4 * 24 * 60 * historyMinute + 7 * historyMinute,
    state: "completed",
    target: historyOriginTarget,
    source: historyCheckedOutTarget,
    freshness: "current",
    excludedUncommittedTotal: 0,
  },
];

const historyScenario: FakeScenario = {
  ...buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: cleanReview,
  }),
  repository: historyRepository,
  targets: [...fakeTargets, sourceBranchTarget],
  source: sourceBranchTarget,
  movedSourceRevision: "0f1e2d3c4b5a69788796a5b4c3d2e1f00a1b2c3d",
  historyRuns,
};

const historyEmptyScenario: FakeScenario = {
  ...buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: cleanReview,
  }),
  repository: historyEmptyRepository,
  targets: fakeTargets,
  historyRuns: [],
};

export const syntheticScenarios: Readonly<Record<string, FakeScenario>> = {
  clean: cleanWithTests,
  "source-branch": sourceBranchScenario,
  "source-branch-stale": sourceBranchStaleScenario,
  history: historyScenario,
  "history-empty": historyEmptyScenario,
  "polyglot-tests": withStructural(
    buildSyntheticScenario({
      areaTitles: ["Name validation"],
      changedFileCount: 1,
      coveredFileCount: 1,
      review: cleanReview,
    }),
    codeStructural(polyglotRelatedTests),
  ),
  "clean-confirmed": buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: { ...cleanReview, recommendation: "noDefectsConfirmed" },
  }),
  findings: buildSyntheticScenario({
    areaTitles: [...threeAreaTitles, "Configuration defaults"],
    changedFileCount: 9,
    coveredFileCount: 7,
    review: {
      status: "ran",
      recommendation: "defectsToFix",
      withheldCount: 2,
      failureReason: null,
    },
    findings: mixedFindings,
    validationRemovals: [
      {
        scope: "finding",
        id: "finding-6",
        reason: "The finding cited no changed line.",
      },
      {
        scope: "statement",
        id: "claim-area-2-step-3",
        reason: "The statement quoted code that is not in the change.",
      },
      {
        scope: "relationship",
        id: "relationship-3-1",
        reason: "The relationship named a participant that does not exist.",
      },
    ],
  }),
  "review-not-run": buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: unrunReview("notRun", null),
  }),
  "review-too-large": buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: unrunReview("tooLarge", null),
  }),
  ...failedScenarios,
  "review-failed-unknown": buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: unrunReview("failed", null),
  }),
  limitations: buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 10,
    coveredFileCount: 5,
    review: {
      status: "ran",
      recommendation: "issuesWorthAddressing",
      withheldCount: 0,
      failureReason: null,
    },
    findings: [mixedFindings[2]!],
    limitations: [
      {
        kind: "fileNotRead",
        path: syntheticPath(5),
        detail: "larger than the configured blob bound",
      },
      {
        kind: "fileNotRead",
        path: syntheticPath(6),
        detail: "larger than the configured blob bound",
      },
      {
        kind: "fileNotQuoted",
        path: syntheticPath(7),
        detail: "no evidence was selected for this file",
      },
      {
        kind: "fileNotQuoted",
        path: syntheticPath(8),
        detail: "excluded by the evidence policy",
      },
      {
        kind: "uncommittedWorkExcluded",
        path: null,
        detail: "Uncommitted work is not part of the analysis.",
      },
    ],
    omissionSummaries: [
      {
        sourceKind: "fileNotRead",
        reason: "larger than the configured blob bound",
        totalCount: 2,
        sampleCount: 2,
        resolvedSampleCount: 2,
      },
      {
        sourceKind: "noEvidenceSelected",
        reason: "no evidence was selected for this file",
        totalCount: 1,
        sampleCount: 1,
        resolvedSampleCount: 1,
      },
      {
        sourceKind: "policyExcluded",
        reason: "excluded by the evidence policy",
        totalCount: 1,
        sampleCount: 1,
        resolvedSampleCount: 1,
      },
    ],
  }),
  "one-area": withStructural(
    buildSyntheticScenario({
      areaTitles: ["Order intake validation"],
      changedFileCount: 3,
      coveredFileCount: 3,
      review: cleanReview,
    }),
    codeStructural([]),
  ),
  "no-supported-languages": withStructural(
    buildSyntheticScenario({
      areaTitles: ["Binary and documentation only"],
      changedFileCount: 3,
      coveredFileCount: 1,
      review: cleanReview,
    }),
    unsupportedStructural,
  ),
  "partial-languages": withStructural(
    buildSyntheticScenario({
      areaTitles: threeAreaTitles,
      changedFileCount: 7,
      coveredFileCount: 5,
      review: cleanReview,
    }),
    partialLanguagesStructural,
  ),
  "legacy-not-analyzed": withStructural(
    buildSyntheticScenario({
      areaTitles: threeAreaTitles,
      changedFileCount: 7,
      coveredFileCount: 5,
      review: cleanReview,
    }),
    emptyStructural,
  ),
  "truncated-related-tests": withStructural(
    buildSyntheticScenario({
      areaTitles: threeAreaTitles,
      changedFileCount: 7,
      coveredFileCount: 5,
      review: cleanReview,
    }),
    truncatedStructural,
  ),
  "unexplained-only-tests": withStructural(
    buildSyntheticScenario({
      areaTitles: threeAreaTitles,
      changedFileCount: 7,
      coveredFileCount: 7,
      review: cleanReview,
    }),
    unexplainedOnlyStructural,
  ),
  "f9-cited-unavailable": f9CitedUnavailableScenario,
  "twenty-areas": buildSyntheticScenario({
    areaTitles: twentyAreaTitles,
    changedFileCount: 26,
    coveredFileCount: 22,
    review: {
      status: "ran",
      recommendation: "defectsToFix",
      withheldCount: 0,
      failureReason: null,
    },
    findings: twentyAreaFindings,
  }),
  "with-context": buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: cleanReview,
    changeContextProvided: true,
  }),
  "long-paths-and-names": longPathsAndNamesScenario,
  "zero-areas": zeroAreasScenario,
  "checker-ran": buildCheckerRanScenario(),
  "code-view": {
    completionState: "completedWithLimitations",
    readingModel: codeViewReadingModel,
    changedFiles: codeViewChangedFiles,
    facts: [
      {
        kind: "changedFilesCaptured",
        count: codeViewChangedFiles.length,
        detail: null,
      },
      {
        kind: "disclosedEvidenceNodes",
        count: codeViewEvidence.length,
        detail: null,
      },
    ],
    validationRemovals: [],
    changeContextProvided: false,
    files: fakeFiles,
  },
};
