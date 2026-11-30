import type { ReadingAssuranceKind } from "../../Analysis/Models/ReadingAssuranceKind";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";
import type { OverviewChecks } from "../Models/OverviewChecks";
import type { OverviewOutcome } from "../Models/OverviewOutcome";
import { keyByOccurrence } from "./keyByOccurrence";
import { projectRemovals } from "./projectRemovals";

const summarisedAssuranceKinds: readonly ReadingAssuranceKind[] = [
  "checkerNotRun",
  "buildNotExecuted",
  "testsNotExecuted",
  "reviewNotRun",
  "reviewFailed",
  "reviewTooLarge",
];

/** Collects what the run did and did not check, from assurances, limitations, omissions, and validation removals. */
export function projectChecks(
  model: ReadingModel,
  outcome: OverviewOutcome,
  validationRemovals: readonly ValidationRemoval[] | null,
): OverviewChecks {
  const hasAssurance = (kind: ReadingAssuranceKind): boolean =>
    model.assurances.some((assurance) => assurance.kind === kind);
  const keptLimitations = model.limitations.filter(
    (limitation) => limitation.kind !== "uncommittedWorkExcluded",
  );
  return {
    checkerNotRun: hasAssurance("checkerNotRun"),
    buildAndTestsNotRun:
      hasAssurance("buildNotExecuted") || hasAssurance("testsNotExecuted"),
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
          limitation.kind === summary.sourceKind && limitation.path !== null
            ? [limitation.path]
            : [],
        ),
      })),
      (omission) => omission.summary.sourceKind,
    ),
    removals: projectRemovals(validationRemovals),
  };
}
