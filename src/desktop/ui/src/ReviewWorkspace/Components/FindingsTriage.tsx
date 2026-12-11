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

  if (presentSeverities.length === 0 || findings.length === 0) {
    return null;
  }

  const showFilterBar = presentSeverities.length >= 2;
  const activeFilter = showFilterBar ? filter : null;
  const visible =
    activeFilter === null
      ? findings
      : findings.filter((finding) => finding.severity === activeFilter);

  return (
    <div className="findings-triage">
      {showFilterBar ? (
        <div
          className="triage-filters"
          role="group"
          aria-label="Filter findings by severity"
        >
          <button
            type="button"
            className="triage-filter tabular-nums"
            aria-pressed={activeFilter === null}
            onClick={() => setFilter(null)}
          >
            All ({findings.length})
          </button>
          {presentSeverities.map((severity) => (
            <button
              key={severity}
              type="button"
              className="triage-filter tabular-nums"
              data-severity={severity}
              aria-pressed={activeFilter === severity}
              onClick={() =>
                setFilter((current) => (current === severity ? null : severity))
              }
            >
              {describeSeverityCount(severity, counts[severity])}
            </button>
          ))}
        </div>
      ) : null}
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
              <span className="triage-row-body">
                <span className="triage-row-title">{finding.title}</span>
                {finding.location === null ? null : (
                  <code className="triage-row-location">
                    {finding.location}
                  </code>
                )}
              </span>
              <span className="triage-row-area" title={finding.areaLabel}>
                {finding.areaLabel}
              </span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
