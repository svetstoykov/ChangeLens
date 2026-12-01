import { findingSeverityOrder } from "../Constants/findingConstants";
import type { SeverityCounts } from "../Models/SeverityCounts";
import { describeSeverityCount } from "../Services/describeSeveritySummary";

export interface ReviewRailCountsProps {
  readonly counts: SeverityCounts | null;
}

/** Shows the non-zero finding counts of a rail entry as compact severity badges; the entry's label carries the spoken form. */
export function ReviewRailCounts({ counts }: ReviewRailCountsProps) {
  if (counts === null) return null;
  const present = findingSeverityOrder.filter(
    (severity) => counts[severity] > 0,
  );
  if (present.length === 0) return null;
  return (
    <span className="review-rail-counts" aria-hidden="true">
      {present.map((severity) => (
        <span
          key={severity}
          className="review-rail-count"
          data-severity={severity}
          title={describeSeverityCount(severity, counts[severity])}
        >
          {counts[severity]}
        </span>
      ))}
    </span>
  );
}
