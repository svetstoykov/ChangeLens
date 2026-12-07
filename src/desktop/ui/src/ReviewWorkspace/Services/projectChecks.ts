import type { ReadingAssuranceKind } from "../../Analysis/Models/ReadingAssuranceKind";
import type { ReadingLimitationKind } from "../../Analysis/Models/ReadingLimitationKind";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingOmissionSourceKind } from "../../Analysis/Models/ReadingOmissionSourceKind";
import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";
import { limitationReasonSeparator } from "../Constants/readingLimitationConstants";
import type { OverviewChecks } from "../Models/OverviewChecks";
import type { OverviewOutcome } from "../Models/OverviewOutcome";
import type { OverviewStructural } from "../Models/OverviewStructural";
import { keyByOccurrence } from "./keyByOccurrence";
import { pluralize } from "./pluralize";
import { projectRemovals } from "./projectRemovals";
import { describeStructuralChecksSummary } from "./projectStructuralSummary";

const summarisedAssuranceKinds: readonly ReadingAssuranceKind[] = [
  "checkerNotRun",
  "buildNotExecuted",
  "testsNotExecuted",
  "reviewNotRun",
  "reviewFailed",
  "reviewTooLarge",
];

const limitationKindBySourceKind: Readonly<
  Record<ReadingOmissionSourceKind, ReadingLimitationKind>
> = {
  fileNotRead: "fileNotRead",
  noEvidenceSelected: "fileNotQuoted",
  policyExcluded: "fileNotQuoted",
};

/** Collects what the run did and did not check, from assurances, limitations, omissions, and validation removals. */
export function projectChecks(
  model: ReadingModel,
  outcome: OverviewOutcome,
  validationRemovals: readonly ValidationRemoval[] | null,
  structural: OverviewStructural,
): OverviewChecks {
  const hasAssurance = (kind: ReadingAssuranceKind): boolean =>
    model.assurances.some((assurance) => assurance.kind === kind);
  const keptLimitations = model.limitations.filter(
    (limitation) => limitation.kind !== "uncommittedWorkExcluded",
  );
  const checkerNotRun = hasAssurance("checkerNotRun");
  const buildAndTestsNotRun =
    hasAssurance("buildNotExecuted") || hasAssurance("testsNotExecuted");
  const omissionCount = model.omissionSummaries.length;
  const withheldCount = model.review.withheldCount;
  const removalCount = validationRemovals?.length ?? 0;
  const summaryParts = [
    checkerNotRun ? "Claims not independently checked" : null,
    buildAndTestsNotRun ? "Build and tests not run" : null,
    describeStructuralChecksSummary(structural),
    describeReviewShortState(model.review.status),
    keptLimitations.length > 0
      ? `${keptLimitations.length} ${pluralize(keptLimitations.length, "limitation", "limitations")}`
      : null,
    omissionCount > 0
      ? `${omissionCount} ${pluralize(omissionCount, "omission summary", "omission summaries")}`
      : null,
    withheldCount > 0
      ? `${withheldCount} ${pluralize(withheldCount, "finding", "findings")} withheld`
      : null,
    removalCount > 0
      ? `${removalCount} validation ${pluralize(removalCount, "removal", "removals")}`
      : null,
  ].filter((part): part is string => part !== null);
  return {
    structural,
    summary:
      summaryParts.length > 0
        ? summaryParts.join(" · ")
        : "No gaps recorded for this run",
    checkerNotRun,
    buildAndTestsNotRun,
    reviewState:
      outcome.kind === "available" ? "The AI review ran." : outcome.reason,
    notes: keyByOccurrence(
      model.assurances.filter(
        (assurance) => !summarisedAssuranceKinds.includes(assurance.kind),
      ),
      (assurance) => `${assurance.kind}:${assurance.claimId ?? "run"}`,
    ).map(({ key, value }) => ({ key, value: value.detail })),
    limitations: keyByOccurrence(
      keptLimitations,
      (limitation) => `${limitation.kind}:${limitation.path ?? "run"}`,
    ),
    omissions: keyByOccurrence(
      model.omissionSummaries.map((summary) => ({
        summary,
        paths: model.limitations.flatMap((limitation) =>
          limitation.kind === limitationKindBySourceKind[summary.sourceKind] &&
          limitation.path !== null &&
          limitation.detail
            .split(limitationReasonSeparator)
            .includes(summary.reason)
            ? [limitation.path]
            : [],
        ),
      })),
      (omission) => omission.summary.sourceKind,
    ),
    removals: projectRemovals(validationRemovals),
  };
}

function describeReviewShortState(
  status: ReadingModel["review"]["status"],
): string | null {
  switch (status) {
    case "ran":
      return null;
    case "notRun":
      return "Review not run";
    case "failed":
      return "Review failed";
    case "tooLarge":
      return "Review too large";
  }
}
