import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import { reviewDestinationHeadingId } from "../Constants/reviewNavigationConstants";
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
  return (
    <article className="area-view" aria-labelledby={reviewDestinationHeadingId}>
      <header className="area-view-heading">
        <h3 id={reviewDestinationHeadingId} tabIndex={-1}>
          Across the change
        </h3>
      </header>
      <p className="area-view-note">
        Findings that span the change rather than one area.
      </p>
      <FindingList findings={findings} quoteIndex={quoteIndex} />
    </article>
  );
}
