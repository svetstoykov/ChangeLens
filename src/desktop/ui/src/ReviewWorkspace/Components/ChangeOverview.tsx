import type { ActionError } from "../../Actions/Models/ActionError";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { OverviewChangedFile } from "../Models/OverviewChangedFile";
import type { ReviewOverview } from "../Models/ReviewOverview";
import type { TriageFinding } from "../Models/TriageFinding";
import { AreaCardList } from "./AreaCardList";
import { ChecksPanel } from "./ChecksPanel";
import { CoverageSummary } from "./CoverageSummary";
import { InspectDiffAction } from "./InspectDiffAction";
import { OutcomePanel } from "./OutcomePanel";
import { ThesisCard } from "./ThesisCard";
import { UncommittedNotice } from "./UncommittedNotice";

export interface ChangeOverviewProps {
  readonly overview: ReviewOverview;
  readonly quoteIndex: ClaimQuoteIndex;
  readonly changedFilesError: ActionError | null;
  readonly onOpenArea: (areaId: string) => void;
  readonly onOpenFinding: (finding: TriageFinding) => void;
  readonly onOpenChangedFile: (file: OverviewChangedFile) => void;
}

export function ChangeOverview({
  overview,
  quoteIndex,
  changedFilesError,
  onOpenArea,
  onOpenFinding,
  onOpenChangedFile,
}: ChangeOverviewProps) {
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
        onOpenFinding={onOpenFinding}
      />
      <UncommittedNotice notices={overview.uncommittedNotices} />
      <section
        className="overview-areas"
        aria-labelledby="overview-areas-heading"
      >
        <header className="overview-areas-heading">
          <h3 id="overview-areas-heading">Areas</h3>
          {onlyArea === undefined ? null : (
            <InspectDiffAction onInspect={() => onOpenArea(onlyArea.id)} />
          )}
        </header>
        <CoverageSummary
          coverage={overview.coverage}
          loadError={changedFilesError}
          onOpenChangedFile={onOpenChangedFile}
        />
        <AreaCardList cards={overview.areaCards} onOpenArea={onOpenArea} />
      </section>
      <ChecksPanel checks={overview.checks} />
    </div>
  );
}
