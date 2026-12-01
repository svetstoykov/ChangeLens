import type { ReadingOmissionSummary } from "../../Analysis/Models/ReadingOmissionSummary";

export interface OverviewOmission {
  readonly summary: ReadingOmissionSummary;
  readonly paths: readonly string[];
}
