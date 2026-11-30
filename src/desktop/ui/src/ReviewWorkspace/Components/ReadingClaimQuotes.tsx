import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { splitQuoteByFocus } from "../Services/splitQuoteByFocus";

export interface ReadingClaimQuotesProps {
  readonly claimId: string;
  readonly quoteIndex: ClaimQuoteIndex;
}

export function ReadingClaimQuotes({
  claimId,
  quoteIndex,
}: ReadingClaimQuotesProps) {
  const quotes = quoteIndex.get(claimId);
  if (quotes === undefined || quotes.length === 0) return null;

  return (
    <ul className="reading-quotes">
      {quotes.map(({ key, citation, evidence }) => {
        const segments = splitQuoteByFocus(
          evidence.text,
          evidence.startLine,
          evidence.nodeId,
          citation.focus,
        );
        return (
          <li key={key} className="reading-quote">
            <div className="reading-quote-meta">
              <code className="reading-quote-path">{evidence.path}</code>
              <span className="reading-quote-lines">
                {evidence.startLine}–{evidence.endLine}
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
          </li>
        );
      })}
    </ul>
  );
}
