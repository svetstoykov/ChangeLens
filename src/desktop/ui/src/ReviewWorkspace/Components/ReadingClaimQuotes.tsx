import { useId, useState } from "react";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { ReadingQuotePanel } from "./ReadingQuotePanel";

export interface ReadingClaimQuotesProps {
  readonly claimId: string;
  readonly quoteIndex: ClaimQuoteIndex;
}

export function ReadingClaimQuotes({
  claimId,
  quoteIndex,
}: ReadingClaimQuotesProps) {
  const panelId = useId();
  const [openKey, setOpenKey] = useState<string | null>(null);
  const [showAll, setShowAll] = useState(false);

  const quotes = quoteIndex.get(claimId);
  if (quotes === undefined || quotes.length === 0) return null;

  const openQuote = quotes.find((quote) => quote.key === openKey);

  function toggle(key: string) {
    setShowAll(false);
    setOpenKey((current) => (current === key ? null : key));
  }

  return (
    <div className="reading-quotes">
      <ul className="reading-quote-chips">
        {quotes.map(({ key, evidence }) => {
          const isOpen = key === openKey;
          const basename = evidence.path.split("/").pop() ?? evidence.path;
          const range = `${evidence.startLine}–${evidence.endLine}`;
          return (
            <li key={key}>
              <button
                type="button"
                className="reading-quote-chip"
                title={evidence.path}
                aria-label={`${evidence.path}, lines ${range}`}
                aria-expanded={isOpen}
                aria-controls={isOpen ? panelId : undefined}
                onClick={() => toggle(key)}
              >
                {basename} {range}
              </button>
            </li>
          );
        })}
      </ul>
      {openQuote !== undefined ? (
        <ReadingQuotePanel
          id={panelId}
          evidence={openQuote.evidence}
          focus={openQuote.citation.focus}
          showAll={showAll}
          onShowAll={() => setShowAll(true)}
        />
      ) : null}
    </div>
  );
}
