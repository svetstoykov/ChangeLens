import type { ReadingAssuranceKind } from "../../Analysis/Models/ReadingAssuranceKind";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingReviewFailureReason } from "../../Analysis/Models/ReadingReviewFailureReason";
import type { ReadingReviewRecommendation } from "../../Analysis/Models/ReadingReviewRecommendation";
import type { ReadingReviewStatus } from "../../Analysis/Models/ReadingReviewStatus";
import type { OverviewOutcome } from "../Models/OverviewOutcome";
import { pluralize } from "./pluralize";

export function projectOutcome(model: ReadingModel): OverviewOutcome {
  const { review } = model;
  if (review.status === "ran" && review.recommendation !== null) {
    return {
      kind: "available",
      recommendation: review.recommendation,
      headline: describeRecommendation(review.recommendation),
      showCleanReviewCaveat: review.recommendation === "noDefectsFound",
      withheldNote:
        review.withheldCount > 0
          ? describeWithheld(review.withheldCount)
          : null,
    };
  }
  const failureSentence =
    review.status === "failed" && review.failureReason !== null
      ? describeFailureReason(review.failureReason)
      : null;
  return {
    kind: "unavailable",
    reason:
      failureSentence ??
      findAssuranceDetail(model, unavailableAssuranceKind(review.status)) ??
      "The review did not produce a result.",
  };
}

function describeRecommendation(
  recommendation: ReadingReviewRecommendation,
): string {
  switch (recommendation) {
    case "defectsToFix":
      return "Defects to fix";
    case "issuesWorthAddressing":
      return "Issues worth addressing";
    case "noDefectsFound":
      return "No defects found";
    case "noDefectsConfirmed":
      return "No defects confirmed; this review is incomplete.";
  }
}

function describeWithheld(count: number): string {
  return `${count} ${pluralize(count, "finding was", "findings were")} withheld because ${pluralize(count, "it", "they")} did not meet publication requirements.`;
}

function describeFailureReason(reason: ReadingReviewFailureReason): string {
  switch (reason) {
    case "outputLimit":
      return "The reviewer's reply was cut off at its output limit.";
    case "emptyReply":
      return "The reviewer returned an empty reply.";
    case "parseFailure":
      return "The reviewer's reply could not be read.";
    case "timeout":
      return "The reviewer did not reply in time.";
    case "providerError":
      return "The AI provider returned an error.";
  }
}

function unavailableAssuranceKind(
  status: ReadingReviewStatus,
): ReadingAssuranceKind | null {
  switch (status) {
    case "notRun":
      return "reviewNotRun";
    case "failed":
      return "reviewFailed";
    case "tooLarge":
      return "reviewTooLarge";
    case "ran":
      return null;
  }
}

function findAssuranceDetail(
  model: ReadingModel,
  kind: ReadingAssuranceKind | null,
): string | null {
  if (kind === null) return null;
  return (
    model.assurances.find((assurance) => assurance.kind === kind)?.detail ??
    null
  );
}
