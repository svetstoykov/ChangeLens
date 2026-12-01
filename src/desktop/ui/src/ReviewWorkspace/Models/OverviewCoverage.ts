import type { OverviewCoverageGroup } from "./OverviewCoverageGroup";

export interface OverviewCoverage {
  readonly explained: number;
  readonly changed: number | null;
  readonly unexplained: readonly OverviewCoverageGroup[] | null;
}
