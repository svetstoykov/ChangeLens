import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { ReviewOverview } from "../Models/ReviewOverview";
import { AreaCardList } from "./AreaCardList";
import { ChecksPanel } from "./ChecksPanel";
import { InspectDiffAction } from "./InspectDiffAction";
import { OutcomePanel } from "./OutcomePanel";
import { ThesisCard } from "./ThesisCard";
import { UncommittedNotice } from "./UncommittedNotice";

export interface ChangeOverviewProps {
  readonly overview: ReviewOverview;
  readonly quoteIndex: ClaimQuoteIndex;
}

export function ChangeOverview({ overview, quoteIndex }: ChangeOverviewProps) {
  const onlyArea =
    overview.areaCards.length === 1 ? overview.areaCards[0] : undefined;

  return (
    <div className="change-overview">
      {overview.thesis === null ? null : (
        <ThesisCard thesis={overview.thesis} quoteIndex={quoteIndex} />
      )}
      <OutcomePanel
        outcome={overview.outcome}
        severityCounts={overview.severityCounts}
        triage={overview.triage}
      />
      <UncommittedNotice notices={overview.uncommittedNotices} />
      <section
        className="overview-areas"
        aria-labelledby="overview-areas-heading"
      >
        <header className="overview-areas-heading">
          <h3 id="overview-areas-heading">Areas</h3>
          <p className="overview-coverage">{overview.coverage}</p>
          {onlyArea === undefined ? null : (
            <InspectDiffAction anchorId={onlyArea.anchorId} />
          )}
        </header>
        <AreaCardList cards={overview.areaCards} />
      </section>
      <ChecksPanel checks={overview.checks} />
    </div>
  );
}
