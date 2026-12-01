import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import { reviewDestinationHeadingId } from "../Constants/reviewNavigationConstants";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { describeReadingShape } from "../Services/describeReadingShape";
import { FindingList } from "./FindingList";
import { ReadingAreaSection } from "./ReadingAreaSection";
import { ReadingClaimQuotes } from "./ReadingClaimQuotes";

export interface AreaViewProps {
  readonly area: ReadingArea;
  readonly number: number;
  readonly areaCount: number;
  readonly findings: readonly ReadingFinding[];
  readonly quoteIndex: ClaimQuoteIndex;
  readonly previousArea: ReadingArea | null;
  readonly nextArea: ReadingArea | null;
  readonly onOpenArea: (areaId: string) => void;
}

export function AreaView({
  area,
  number,
  areaCount,
  findings,
  quoteIndex,
  previousArea,
  nextArea,
  onOpenArea,
}: AreaViewProps) {
  return (
    <article className="area-view" aria-labelledby={reviewDestinationHeadingId}>
      <header className="area-view-heading">
        <p className="eyebrow">
          Area {number} of {areaCount}
        </p>
        <h3 id={reviewDestinationHeadingId} tabIndex={-1}>
          {area.title}
        </h3>
        <span className="reading-shape-label">
          {describeReadingShape(area.shape)}
        </span>
      </header>
      {area.summary === null ? null : (
        <div className="reading-statement">
          <p className="reading-statement-text">{area.summary.text}</p>
          <ReadingClaimQuotes
            claimId={area.summary.claimId}
            quoteIndex={quoteIndex}
          />
        </div>
      )}
      {findings.length === 0 ? null : (
        <section className="area-findings" aria-label="Findings in this area">
          <h4>Findings ({findings.length})</h4>
          <FindingList findings={findings} quoteIndex={quoteIndex} />
        </section>
      )}
      <ReadingAreaSection area={area} quoteIndex={quoteIndex} />
      {previousArea === null && nextArea === null ? null : (
        <nav className="area-pager" aria-label="Previous and next area">
          {previousArea === null ? null : (
            <button
              type="button"
              className="area-pager-previous"
              onClick={() => onOpenArea(previousArea.id)}
            >
              <span className="area-pager-direction">
                <span aria-hidden="true">← </span>Previous area
              </span>
              <span className="area-pager-title">{previousArea.title}</span>
            </button>
          )}
          {nextArea === null ? null : (
            <button
              type="button"
              className="area-pager-next"
              onClick={() => onOpenArea(nextArea.id)}
            >
              <span className="area-pager-direction">
                Next area<span aria-hidden="true"> →</span>
              </span>
              <span className="area-pager-title">{nextArea.title}</span>
            </button>
          )}
        </nav>
      )}
    </article>
  );
}
