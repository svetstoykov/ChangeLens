import type { ReadingReviewRecommendation } from "../../Analysis/Models/ReadingReviewRecommendation";

export type OverviewOutcome =
  | {
      readonly kind: "available";
      readonly recommendation: ReadingReviewRecommendation;
      readonly headline: string;
      readonly showCleanReviewCaveat: boolean;
      readonly withheldNote: string | null;
    }
  | {
      readonly kind: "unavailable";
      readonly reason: string;
    };
