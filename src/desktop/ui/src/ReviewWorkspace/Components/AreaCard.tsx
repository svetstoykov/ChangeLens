import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import type { OverviewAreaTests } from "../Models/OverviewAreaTests";
import { findingSeverityOrder } from "../Constants/findingConstants";
import { describeSeverityCount } from "../Services/describeSeveritySummary";
import { pluralize } from "../Services/pluralize";
import { sanitizeReadingProse } from "../Services/sanitizeReadingProse";

function describeTests(tests: OverviewAreaTests): string {
  switch (tests.state) {
    case "unknown":
      return "Tests not analyzed";
    case "unsupported":
      return "Tests unsupported";
    case "none":
      return "0 static tests";
    case "truncated":
      return "Tests truncated";
    case "linked":
      return tests.caseCount > 0
        ? `${tests.caseCount} static ${pluralize(tests.caseCount, "test", "tests")}`
        : `${tests.fileCount} static test ${pluralize(tests.fileCount, "file", "files")}`;
  }
}

export interface AreaCardProps {
  readonly card: OverviewAreaCard;
  readonly onOpen: (areaId: string) => void;
}

export function AreaCard({ card, onOpen }: AreaCardProps) {
  const counts = card.findingCounts;
  const present =
    counts === null
      ? []
      : findingSeverityOrder.filter((severity) => counts[severity] > 0);
  const summaryText =
    card.summary === null ? null : sanitizeReadingProse(card.summary);

  return (
    <li className="area-card">
      <button
        type="button"
        className="area-card-button"
        onClick={() => onOpen(card.id)}
      >
        <span className="area-card-header">
          <span className="area-card-number tabular-nums" aria-hidden="true">
            {card.number}
          </span>
          <span className="area-card-title">{card.title}</span>
        </span>
        {summaryText === null ? null : (
          <span className="area-card-summary">{summaryText}</span>
        )}
        <span className="area-card-meta tabular-nums">
          <span>
            {card.fileCount} {pluralize(card.fileCount, "file", "files")}
          </span>
          <span className="area-card-tests" data-state={card.tests.state}>
            {describeTests(card.tests)}
          </span>
          {present.length > 0 && counts !== null ? (
            <span className="area-card-findings">
              {present.map((severity) => (
                <span
                  key={severity}
                  className="severity-count"
                  data-severity={severity}
                >
                  {describeSeverityCount(severity, counts[severity])}
                </span>
              ))}
            </span>
          ) : null}
        </span>
      </button>
    </li>
  );
}
