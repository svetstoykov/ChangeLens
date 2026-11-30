import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import { reviewAcrossTheChangeAnchorId } from "../Constants/reviewAnchors";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { FindingList } from "./FindingList";

export interface AcrossTheChangeSectionProps {
  readonly findings: readonly ReadingFinding[];
  readonly quoteIndex: ClaimQuoteIndex;
}

export function AcrossTheChangeSection({
  findings,
  quoteIndex,
}: AcrossTheChangeSectionProps) {
  if (findings.length === 0) return null;

  return (
    <section
      id={reviewAcrossTheChangeAnchorId}
      className="reading-area"
      aria-label="Across the change"
      tabIndex={-1}
    >
      <header className="reading-area-heading">
        <h4>Across the change</h4>
      </header>
      <FindingList findings={findings} quoteIndex={quoteIndex} />
    </section>
  );
}
