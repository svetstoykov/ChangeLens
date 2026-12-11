import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { OverviewThesis } from "../Models/OverviewThesis";
import { sanitizeReadingProse } from "../Services/sanitizeReadingProse";
import { ReadingClaimQuotes } from "./ReadingClaimQuotes";

export interface ThesisCardProps {
  readonly thesis: OverviewThesis;
  readonly quoteIndex: ClaimQuoteIndex;
}

export function ThesisCard({ thesis, quoteIndex }: ThesisCardProps) {
  return (
    <section
      className="overview-thesis"
      aria-labelledby="overview-thesis-heading"
    >
      <header className="overview-thesis-heading">
        <h3 id="overview-thesis-heading" className="eyebrow">
          What changed
        </h3>
        <span className="origin-label" data-origin={thesis.origin}>
          {thesis.origin === "inferred"
            ? "Inferred from implementation"
            : "From change context"}
        </span>
      </header>
      <p className="reading-statement-text thesis-prose">
        {sanitizeReadingProse(thesis.statement.text)}
      </p>
      <ReadingClaimQuotes
        claimId={thesis.statement.claimId}
        quoteIndex={quoteIndex}
      />
    </section>
  );
}
