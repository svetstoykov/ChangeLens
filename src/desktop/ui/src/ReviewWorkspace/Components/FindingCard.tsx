import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import { describeFindingSeverity } from "../Services/describeFindingSeverity";
import { findingAnchorId } from "../Services/findingAnchorId";

export interface FindingCardProps {
  readonly finding: ReadingFinding;
  readonly location?: string | null;
  readonly selected?: boolean;
  readonly onShowEvidence: () => void;
}

export function FindingCard({
  finding,
  location = null,
  selected = false,
  onShowEvidence,
}: FindingCardProps) {
  return (
    <li
      id={findingAnchorId(finding.id)}
      className="finding-card"
      data-severity={finding.severity}
      data-selected={selected}
      tabIndex={-1}
    >
      <header className="finding-card-heading">
        <span className="severity-badge" data-severity={finding.severity}>
          {describeFindingSeverity(finding.severity)}
        </span>
        {location === null ? null : (
          <code className="finding-card-location">{location}</code>
        )}
      </header>
      <strong className="finding-card-title">{finding.title}</strong>
      <dl className="finding-card-details">
        <div>
          <dt>Trigger</dt>
          <dd>{finding.trigger}</dd>
        </div>
        <div>
          <dt>Impact</dt>
          <dd>{finding.impact}</dd>
        </div>
        <div>
          <dt>Fix</dt>
          <dd>{finding.fix}</dd>
        </div>
      </dl>
      <button
        type="button"
        className="finding-card-evidence"
        onClick={onShowEvidence}
      >
        Show evidence
      </button>
    </li>
  );
}
