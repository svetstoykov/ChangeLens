import type { ClaimQuote } from "../Models/ClaimQuote";
import { splitQuoteByFocus } from "../Services/splitQuoteByFocus";
import { windowQuoteLines } from "../Services/windowQuoteLines";

export interface ReadingQuotePanelProps {
  readonly id: string;
  readonly quote: ClaimQuote;
  readonly showAll: boolean;
  readonly onShowAll: () => void;
}

export function ReadingQuotePanel({
  id,
  quote,
  showAll,
  onShowAll,
}: ReadingQuotePanelProps) {
  const { citation, evidence } = quote;
  const quoteWindow = windowQuoteLines(
    evidence.text,
    evidence.startLine,
    evidence.nodeId,
    citation.focus,
  );
  const full = showAll || !quoteWindow.isWindowed;
  const text = full ? evidence.text : quoteWindow.text;
  const startLine = full ? evidence.startLine : quoteWindow.startLine;
  const endLine = full ? evidence.endLine : quoteWindow.endLine;
  const segments = splitQuoteByFocus(
    text,
    startLine,
    evidence.nodeId,
    citation.focus,
  );

  return (
    <div id={id} className="reading-quote">
      <div className="reading-quote-meta">
        <code className="reading-quote-path">{evidence.path}</code>
        <span className="reading-quote-lines">
          {startLine}–{endLine}
        </span>
      </div>
      <pre className="reading-quote-text">
        {segments.map((segment) =>
          segment.focused ? (
            <mark key={segment.key}>{segment.text}</mark>
          ) : (
            <span key={segment.key}>{segment.text}</span>
          ),
        )}
      </pre>
      {full ? null : (
        <button
          type="button"
          className="reading-quote-expand"
          onClick={onShowAll}
        >
          Show all {quoteWindow.totalLines} lines
        </button>
      )}
    </div>
  );
}
