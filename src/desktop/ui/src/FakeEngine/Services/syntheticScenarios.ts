import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ReadingCitation } from "../../Analysis/Models/ReadingCitation";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ReadingLimitation } from "../../Analysis/Models/ReadingLimitation";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingReview } from "../../Analysis/Models/ReadingReview";
import type { ReadingReviewFailureReason } from "../../Analysis/Models/ReadingReviewFailureReason";
import type { FakeScenario } from "../Models/FakeScenario";
import { fakeFiles } from "./fakeFileData";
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
    detail: "exceededMaximumBlobBytes",
  },
  {
    kind: "fileNotRead",
    path: "src/Payments/CurrencyCatalog.cs",
    detail: "exceededMaximumBlobBytes",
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
      reason: "exceededMaximumBlobBytes",
      totalCount: 2,
      sampleCount: 2,
      resolvedSampleCount: 2,
    },
    {
      sourceKind: "fileNotRead",
      reason: "larger than the configured blob bound",
      totalCount: 1,
      sampleCount: 1,
      resolvedSampleCount: 1,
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
  }));

export const syntheticScenarios: Readonly<Record<string, FakeScenario>> = {
  clean: buildSyntheticScenario({
    areaTitles: threeAreaTitles,
    changedFileCount: 7,
    coveredFileCount: 5,
    review: cleanReview,
  }),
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
  "one-area": buildSyntheticScenario({
    areaTitles: ["Order intake validation"],
    changedFileCount: 3,
    coveredFileCount: 3,
    review: cleanReview,
  }),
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
