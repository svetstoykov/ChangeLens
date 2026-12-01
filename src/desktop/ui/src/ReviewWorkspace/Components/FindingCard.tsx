import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { describeFindingSeverity } from "../Services/describeFindingSeverity";
import { findingAnchorId } from "../Services/findingAnchorId";
import { ReadingClaimQuotes } from "./ReadingClaimQuotes";

export interface FindingCardProps {
  readonly finding: ReadingFinding;
  readonly quoteIndex: ClaimQuoteIndex;
}

export function FindingCard({ finding, quoteIndex }: FindingCardProps) {
  return (
    <li
      id={findingAnchorId(finding.id)}
      className="finding-card"
      data-severity={finding.severity}
      tabIndex={-1}
    >
      <header className="finding-card-heading">
        <span className="severity-badge" data-severity={finding.severity}>
          {describeFindingSeverity(finding.severity)}
        </span>
        <strong className="finding-card-title">{finding.title}</strong>
      </header>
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
      <ReadingClaimQuotes
        claimId={`${findingClaimIdPrefix}${finding.id}`}
        quoteIndex={quoteIndex}
      />
    </li>
  );
}
