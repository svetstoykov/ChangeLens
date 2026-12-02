import { useId, useState } from "react";
import type { EvidenceQuote } from "../Models/EvidenceQuote";
import { ReadingQuotePanel } from "./ReadingQuotePanel";

export interface EvidenceQuoteItemProps {
  readonly quote: EvidenceQuote;
}

export function EvidenceQuoteItem({ quote }: EvidenceQuoteItemProps) {
  const id = useId();
  const [showAll, setShowAll] = useState(false);

  return (
    <li className="evidence-quote">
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
