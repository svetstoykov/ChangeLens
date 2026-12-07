import { useId, useState } from "react";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { EvidenceQuote } from "../Models/EvidenceQuote";
import { ReadingQuotePanel } from "./ReadingQuotePanel";

export interface EvidenceQuoteItemProps {
  readonly quote: EvidenceQuote;
  readonly onFocus: (focus: EvidenceFocus) => void;
}

export function EvidenceQuoteItem({ quote, onFocus }: EvidenceQuoteItemProps) {
  const id = useId();
  const [showAll, setShowAll] = useState(false);

  return (
    <li className="evidence-quote">
      {quote.symbols.length === 0 ? null : (
        <ul className="evidence-symbols" aria-label="Enclosing symbols">
          {quote.symbols.map((symbol) => (
            <li key={`${symbol.claimId}:${symbol.nodeId}`}>
              <button
                type="button"
                className="evidence-symbol"
                title={`Open ${symbol.path}:${symbol.startLine}`}
                onClick={() =>
                  onFocus({
                    kind: "claim",
                    claimId: symbol.claimId,
                    nodeId: symbol.nodeId,
                  })
                }
              >
                {symbol.label}
              </button>
            </li>
          ))}
        </ul>
      )}
      <ReadingQuotePanel
        id={id}
        evidence={quote.evidence}
        focus={quote.focus}
        showAll={showAll}
        onShowAll={() => setShowAll(true)}
      />
    </li>
  );
}
