import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";
import type { ReviewDestination } from "./ReviewDestination";

export interface TriageFinding {
  readonly id: string;
  readonly severity: ReadingFindingSeverity;
  readonly title: string;
  readonly areaLabel: string;
  readonly location: string | null;
  readonly destination: ReviewDestination;
}
