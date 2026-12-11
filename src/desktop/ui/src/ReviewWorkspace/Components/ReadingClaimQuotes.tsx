import { useId, useState } from "react";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { ReadingQuotePanel } from "./ReadingQuotePanel";

const collapsedChipLimit = 4;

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
  const [chipsExpanded, setChipsExpanded] = useState(false);

  const quotes = quoteIndex.get(claimId);
  if (quotes === undefined || quotes.length === 0) return null;

  const hasOverflow = quotes.length > collapsedChipLimit;
  const visibleQuotes =
    chipsExpanded || !hasOverflow
      ? quotes
      : quotes.slice(0, collapsedChipLimit);
  const hiddenCount = quotes.length - visibleQuotes.length;
  const openQuote = quotes.find((quote) => quote.key === openKey);

  function toggle(key: string) {
    setShowAll(false);
    setOpenKey((current) => (current === key ? null : key));
  }

  return (
    <div className="reading-quotes">
      <ul className="reading-quote-chips">
        {visibleQuotes.map(({ key, evidence }) => {
          const isOpen = key === openKey;
          const basename = evidence.path.split("/").pop() ?? evidence.path;
          const range = `${evidence.startLine}–${evidence.endLine}`;
          return (
            <li key={key}>
              <button
                type="button"
                className="reading-quote-chip tabular-nums"
                title={`${evidence.path}:${range}`}
                aria-label={`${evidence.path}, lines ${range}`}
                aria-expanded={isOpen}
                aria-controls={isOpen ? panelId : undefined}
                onClick={() => toggle(key)}
              >
                {basename}:{range}
              </button>
            </li>
          );
        })}
        {hasOverflow ? (
          <li>
            <button
              type="button"
              className="reading-quote-overflow-toggle tabular-nums"
              aria-expanded={chipsExpanded}
              onClick={() => {
                if (chipsExpanded) {
                  setOpenKey(null);
                }
                setChipsExpanded(!chipsExpanded);
              }}
            >
              {chipsExpanded ? "Show fewer" : `+${hiddenCount} more`}
            </button>
          </li>
        ) : null}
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
