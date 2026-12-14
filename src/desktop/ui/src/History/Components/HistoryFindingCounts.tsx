import type { AnalysisFindingCounts } from "../../Analysis/Models/AnalysisFindingCounts";

interface HistoryFindingCountsProps {
  readonly counts: AnalysisFindingCounts;
}

const severities = [
  { key: "critical", label: "critical" },
  { key: "warning", label: "warning" },
  { key: "question", label: "question" },
] as const;

function pluralize(label: string, count: number): string {
  return count === 1 ? label : `${label}s`;
}

export function HistoryFindingCounts({ counts }: HistoryFindingCountsProps) {
  const present = severities.filter((severity) => counts[severity.key] > 0);
  if (present.length === 0) return null;

  return (
    <span className="history-finding-counts">
      {present.map((severity) => {
        const count = counts[severity.key];
        const description = `${count} ${pluralize(severity.label, count)}`;
        return (
          <span
            key={severity.key}
            className="history-finding-count"
            data-severity={severity.key}
            title={description}
            aria-label={description}
          >
            {count}
          </span>
        );
      })}
    </span>
  );
}
