import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { EvidenceQuote } from "../Models/EvidenceQuote";
import type { RailFile } from "../Models/RailFile";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import { describeEvidenceFocus } from "../Services/describeEvidenceFocus";
import { selectFocusedQuotes } from "../Services/selectFocusedQuotes";
import { EvidenceQuoteItem } from "./EvidenceQuoteItem";

export interface EvidenceTabProps {
  readonly destination: WorkspaceDestination;
  readonly quotes: readonly EvidenceQuote[];
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
  readonly selectedFile: RailFile | null;
}

export function EvidenceTab({
  destination,
  quotes,
  focus,
  onFocus,
  selectedFile,
}: EvidenceTabProps) {
  const shown = selectFocusedQuotes(quotes, focus);
  const unexplained = destination.kind === "unexplainedFiles";

  return (
    <div className="evidence-tab">
      <p className="evidence-caption">
        <span>{describeEvidenceFocus(focus)}</span>
        {focus.kind === "all" ? null : (
          <button
            type="button"
            className="evidence-show-all"
            onClick={() => onFocus({ kind: "all" })}
          >
            Show all evidence
          </button>
        )}
      </p>
      {unexplained ? (
        <>
          <p className="unknown-state">Not explained by any area</p>
          {selectedFile === null ? null : (
            <p className="unknown-state">
              <code>{selectedFile.path}</code>
            </p>
          )}
        </>
      ) : shown.length === 0 ? (
        <p className="unknown-state">No quoted evidence for this selection.</p>
      ) : (
        <ul className="evidence-quotes">
          {shown.map((quote) => (
            <EvidenceQuoteItem key={quote.key} quote={quote} />
          ))}
        </ul>
      )}
    </div>
  );
}
