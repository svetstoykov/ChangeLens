import type { SeverityCounts } from "./SeverityCounts";

export interface OverviewAreaCard {
  readonly id: string;
  readonly anchorId: string;
  readonly number: number;
  readonly title: string;
  readonly summary: string | null;
  readonly fileCount: number;
  readonly findingCounts: SeverityCounts | null;
}
