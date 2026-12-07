import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import type { OverviewAreaTests } from "../Models/OverviewAreaTests";
import { findingSeverityOrder } from "../Constants/findingConstants";
import { describeSeverityCount } from "../Services/describeSeveritySummary";
import { pluralize } from "../Services/pluralize";

function describeTests(tests: OverviewAreaTests): string {
  switch (tests.state) {
    case "unknown":
      return "Tests: unknown — not analyzed";
    case "unsupported":
      return "Tests: unsupported language";
    case "none":
      return "No directly linked tests";
    case "truncated":
      return "Tests: none published — linked list truncated";
    case "linked":
      return tests.caseCount > 0
        ? `${tests.caseCount} related ${pluralize(tests.caseCount, "test", "tests")} (static)`
        : `${tests.fileCount} linked test ${pluralize(tests.fileCount, "file", "files")} (static)`;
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

  return (
    <li className="area-card">
      <span className="area-card-number" aria-hidden="true">
        {card.number}
      </span>
      <h4 className="area-card-title">
        <button type="button" onClick={() => onOpen(card.id)}>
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
        <li className="area-card-tests" data-state={card.tests.state}>
          {describeTests(card.tests)}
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
      </ul>
    </li>
  );
}
