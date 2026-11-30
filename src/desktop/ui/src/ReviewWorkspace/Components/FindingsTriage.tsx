import { useState } from "react";
import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";
import { Icon } from "../../Visuals/Components/Icon";
import { findingSeverityOrder } from "../Constants/findingConstants";
import type { SeverityCounts } from "../Models/SeverityCounts";
import type { TriageFinding } from "../Models/TriageFinding";
import { describeFindingSeverity } from "../Services/describeFindingSeverity";
import { describeSeverityCount } from "../Services/describeSeveritySummary";
import { jumpToAnchor } from "../Services/jumpToAnchor";

export interface FindingsTriageProps {
  readonly counts: SeverityCounts;
  readonly findings: readonly TriageFinding[];
}

const triageListId = "overview-triage-list";

export function FindingsTriage({ counts, findings }: FindingsTriageProps) {
  const [expanded, setExpanded] = useState(false);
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
      <button
        type="button"
        className="triage-toggle"
        aria-expanded={expanded}
        aria-controls={triageListId}
        onClick={() => setExpanded((current) => !current)}
      >
        <span className="triage-toggle-label">All findings</span>
        <span className="triage-summary">
          {presentSeverities.map((severity) => (
            <span key={severity} data-severity={severity}>
              {describeSeverityCount(severity, counts[severity])}
            </span>
          ))}
        </span>
        <Icon name="chevronDown" />
      </button>
      <div id={triageListId} hidden={!expanded}>
        <div
          className="triage-filters"
          role="group"
          aria-label="Filter by severity"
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
        <ul className="triage-list">
          {visible.map((finding) => (
            <li key={finding.id}>
              <button
                type="button"
                className="triage-row"
                onClick={() => jumpToAnchor(finding.anchorId)}
              >
                <span
                  className="severity-badge"
                  data-severity={finding.severity}
                >
                  {describeFindingSeverity(finding.severity)}
                </span>
                <span className="triage-row-title">{finding.title}</span>
                <span className="triage-row-area">{finding.areaLabel}</span>
                {finding.location === null ? null : (
                  <code className="triage-row-location">
                    {finding.location}
                  </code>
                )}
              </button>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
