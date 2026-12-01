import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ReadingReview } from "../../Analysis/Models/ReadingReview";
import type { ReadingReviewFailureReason } from "../../Analysis/Models/ReadingReviewFailureReason";
import type { FakeScenario } from "../Models/FakeScenario";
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
};
