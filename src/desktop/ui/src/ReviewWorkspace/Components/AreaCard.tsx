import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import { findingSeverityOrder } from "../Constants/findingConstants";
import { describeSeverityCount } from "../Services/describeSeveritySummary";
import { jumpToAnchor } from "../Services/jumpToAnchor";
import { pluralize } from "../Services/pluralize";

export interface AreaCardProps {
  readonly card: OverviewAreaCard;
}

export function AreaCard({ card }: AreaCardProps) {
  const counts = card.findingCounts;
  const present =
    counts === null
      ? []
      : findingSeverityOrder.filter((severity) => counts[severity] > 0);

  return (
    <li className="area-card">
      <span className="area-card-number" aria-hidden="true">
        {card.number}
      </span>
      <h4 className="area-card-title">
        <button type="button" onClick={() => jumpToAnchor(card.anchorId)}>
          {card.title}
        </button>
      </h4>
      {card.summary === null ? null : (
        <p className="area-card-summary">{card.summary}</p>
      )}
      <ul className="area-card-meta">
        <li>
          {card.fileCount} {pluralize(card.fileCount, "file", "files")}
        </li>
        <li className="area-card-findings">
          {counts === null
            ? "Findings unavailable"
            : present.length === 0
              ? "No findings"
              : present.map((severity) => (
                  <span
                    key={severity}
                    className="severity-count"
                    data-severity={severity}
                  >
                    {describeSeverityCount(severity, counts[severity])}
                  </span>
                ))}
        </li>
        <li className="unknown-label">
          Tests: <em>Unknown — not analyzed</em>
        </li>
      </ul>
    </li>
  );
}
