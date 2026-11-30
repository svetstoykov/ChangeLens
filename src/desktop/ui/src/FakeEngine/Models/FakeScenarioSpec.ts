import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ReadingLimitation } from "../../Analysis/Models/ReadingLimitation";
import type { ReadingOmissionSummary } from "../../Analysis/Models/ReadingOmissionSummary";
import type { ReadingReview } from "../../Analysis/Models/ReadingReview";
import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";

/**
 * Input for building a synthetic scenario. Areas are named `area-1` to
 * `area-N` in the order of `areaTitles`. The first `coveredFileCount` changed
 * files are cited by areas, spread round-robin; the rest are not.
 */
export interface FakeScenarioSpec {
  readonly areaTitles: readonly string[];
  readonly changedFileCount: number;
  readonly coveredFileCount: number;
  readonly review: ReadingReview;
  readonly findings?: readonly ReadingFinding[];
  readonly limitations?: readonly ReadingLimitation[];
  readonly omissionSummaries?: readonly ReadingOmissionSummary[];
  readonly validationRemovals?: readonly ValidationRemoval[];
  readonly changeContextProvided?: boolean;
}
