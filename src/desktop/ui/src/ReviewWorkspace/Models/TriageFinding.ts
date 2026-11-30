import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";

export interface TriageFinding {
  readonly id: string;
  readonly severity: ReadingFindingSeverity;
  readonly title: string;
  readonly areaLabel: string;
  readonly location: string | null;
  readonly anchorId: string;
}
