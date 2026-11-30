import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";

export const findingClaimIdPrefix = "finding:";

export const findingSeverityOrder: readonly ReadingFindingSeverity[] = [
  "critical",
  "warning",
  "info",
];
