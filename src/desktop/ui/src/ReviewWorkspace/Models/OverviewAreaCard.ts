import type { OverviewAreaTests } from "./OverviewAreaTests";
import type { SeverityCounts } from "./SeverityCounts";

export interface OverviewAreaCard {
  readonly id: string;
  readonly number: number;
  readonly title: string;
  readonly summary: string | null;
  readonly fileCount: number;
  readonly findingCounts: SeverityCounts | null;
  readonly tests: OverviewAreaTests;
}
