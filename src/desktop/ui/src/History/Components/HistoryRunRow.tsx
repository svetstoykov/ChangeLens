import type { AnalysisRunHistoryEntry } from "../../Analysis/Models/AnalysisRunHistoryEntry";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { RepositoryHead } from "../../Repositories/Models/RepositoryHead";
import {
  describeRunFreshness,
  describeRunOutcome,
  describeRunSource,
  formatRunRequestedAt,
} from "../Services/historyRunPresentation";
import { HistoryFindingCounts } from "./HistoryFindingCounts";

interface HistoryRunRowProps {
  readonly entry: AnalysisRunHistoryEntry;
  readonly head: RepositoryHead;
  readonly onOpen: (entry: AnalysisRunHistoryEntry) => void;
  readonly onDelete: (entry: AnalysisRunHistoryEntry) => void;
}

export function HistoryRunRow({
  entry,
  head,
  onOpen,
  onDelete,
}: HistoryRunRowProps) {
  const sourceLabel = describeRunSource(entry.source, head);
  const targetLabel = shortenTargetRef(entry.target);
  const outcome = describeRunOutcome(entry.state);
  const freshness = describeRunFreshness(entry.freshness);
  const requestedAt = formatRunRequestedAt(entry.requestedAt);

  return (
    <li className="history-run-row">
      <button
        className="history-run-open"
        type="button"
        onClick={() => onOpen(entry)}
      >
        <span className="history-run-primary">
          <time
            className="history-run-time"
            dateTime={new Date(entry.requestedAt).toISOString()}
          >
            {requestedAt}
          </time>
          <span
            className="history-run-comparison"
            title={`${sourceLabel} → ${entry.target}`}
          >
            <code>{sourceLabel}</code>
            <span className="history-run-arrow" aria-hidden="true">
              →
            </span>
            <code>{targetLabel}</code>
          </span>
        </span>
        <span className="history-run-meta">
          <span className="history-run-outcome" data-outcome={entry.state}>
            {outcome}
          </span>
          <span
            className="history-run-freshness"
            data-freshness={entry.freshness}
          >
            {freshness}
          </span>
          {entry.findingCounts === undefined ? null : (
            <HistoryFindingCounts counts={entry.findingCounts} />
          )}
          {entry.excludedUncommittedTotal > 0 ? (
            <span className="history-run-excluded tabular-nums">
              {entry.excludedUncommittedTotal} uncommitted excluded
            </span>
          ) : null}
        </span>
      </button>
      <div className="history-run-actions">
        <button
          className="ghost-button history-run-delete"
          type="button"
          aria-label={`Delete analysis from ${requestedAt}, ${sourceLabel} to ${targetLabel}`}
          onClick={() => onDelete(entry)}
        >
          Delete
        </button>
      </div>
    </li>
  );
}
