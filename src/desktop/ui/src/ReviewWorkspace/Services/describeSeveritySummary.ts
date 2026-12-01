import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";
import type { SeverityCounts } from "../Models/SeverityCounts";
import { findingSeverityOrder } from "../Constants/findingConstants";

/** Names a count of findings of one severity, such as "3 warnings". */
export function describeSeverityCount(
  severity: ReadingFindingSeverity,
  count: number,
): string {
  switch (severity) {
    case "critical":
      return `${count} critical`;
    case "warning":
      return `${count} ${count === 1 ? "warning" : "warnings"}`;
    case "info":
      return `${count} info`;
  }
}

/** Joins the non-zero severity counts, such as "1 critical · 3 warnings · 2 info". */
export function describeSeveritySummary(counts: SeverityCounts): string {
  return findingSeverityOrder
    .filter((severity) => counts[severity] > 0)
    .map((severity) => describeSeverityCount(severity, counts[severity]))
    .join(" · ");
}
