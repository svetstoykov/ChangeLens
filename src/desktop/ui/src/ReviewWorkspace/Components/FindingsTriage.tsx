import { useState } from "react";
import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";
import { findingSeverityOrder } from "../Constants/findingConstants";
import type { SeverityCounts } from "../Models/SeverityCounts";
import type { TriageFinding } from "../Models/TriageFinding";
import { describeFindingSeverity } from "../Services/describeFindingSeverity";
import { describeSeverityCount } from "../Services/describeSeveritySummary";

export interface FindingsTriageProps {
  readonly counts: SeverityCounts;
  readonly findings: readonly TriageFinding[];
  readonly onOpenFinding: (finding: TriageFinding) => void;
}

export function FindingsTriage({
  counts,
  findings,
  onOpenFinding,
}: FindingsTriageProps) {
  const [filter, setFilter] = useState<ReadingFindingSeverity | null>(null);
  const presentSeverities = findingSeverityOrder.filter(
    (severity) => counts[severity] > 0,
  );

  if (presentSeverities.length === 0) {
    return <p className="triage-empty">No findings</p>;
  }

  const visible =
    filter === null
      ? findings
      : findings.filter((finding) => finding.severity === filter);

  return (
    <div className="findings-triage">
      <div
        className="triage-filters"
        role="group"
        aria-label="Filter findings by severity"
      >
        {presentSeverities.map((severity) => (
          <button
            key={severity}
            type="button"
            className="triage-filter"
            data-severity={severity}
            aria-pressed={filter === severity}
            onClick={() =>
              setFilter((current) => (current === severity ? null : severity))
            }
          >
            {describeSeverityCount(severity, counts[severity])}
          </button>
        ))}
      </div>
      <ul className="triage-list" aria-label="Findings">
        {visible.map((finding) => (
          <li key={finding.id}>
            <button
              type="button"
              className="triage-row"
              onClick={() => onOpenFinding(finding)}
            >
              <span className="severity-badge" data-severity={finding.severity}>
                {describeFindingSeverity(finding.severity)}
              </span>
              <span className="triage-row-title">{finding.title}</span>
              <span className="triage-row-area">{finding.areaLabel}</span>
              {finding.location === null ? null : (
                <code className="triage-row-location">{finding.location}</code>
              )}
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
