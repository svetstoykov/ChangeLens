import type { ActionError } from "../../Actions/Models/ActionError";
import { Icon } from "../../Visuals/Components/Icon";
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
  readonly limitationStepCount: number | null;
  readonly onOpenArea: (areaId: string) => void;
  readonly onOpenFinding: (finding: TriageFinding) => void;
  readonly onOpenChangedFile: (file: OverviewChangedFile) => void;
}

export function ChangeOverview({
  overview,
  quoteIndex,
  changedFilesError,
  limitationStepCount,
  onOpenArea,
  onOpenFinding,
  onOpenChangedFile,
}: ChangeOverviewProps) {
  const onlyArea =
    overview.areaCards.length === 1 ? overview.areaCards[0] : undefined;

  return (
    <div className="change-overview">
      <div className="overview-main">
        <OutcomePanel
          outcome={overview.outcome}
          severityCounts={overview.severityCounts}
          triage={overview.triage}
          changedFileCount={overview.coverage.changed}
          limitationStepCount={limitationStepCount}
          onOpenFinding={onOpenFinding}
        />

        <UncommittedNotice notices={overview.uncommittedNotices} />

        {overview.thesis === null ? null : (
          <ThesisCard thesis={overview.thesis} quoteIndex={quoteIndex} />
        )}

        <section
          className="overview-areas"
          aria-labelledby="overview-areas-heading"
        >
          <header className="overview-areas-heading">
            <h3 id="overview-areas-heading" className="eyebrow tabular-nums">
              Behavioural areas ({overview.areaCards.length})
            </h3>
            <span className="overview-areas-hint">
              {overview.areaCards.length > 0
                ? "Click an area to inspect code"
                : "No behavioural areas published"}
            </span>
            {onlyArea === undefined ? null : (
              <InspectDiffAction onInspect={() => onOpenArea(onlyArea.id)} />
            )}
          </header>
          <AreaCardList cards={overview.areaCards} onOpenArea={onOpenArea} />
        </section>
      </div>

      <aside className="overview-rail" aria-label="Analysis metadata">
        {overview.structural.stackLabel === null ? null : (
          <section
            className="overview-rail-card overview-stack"
            aria-label="Detected stack"
          >
            <header className="rail-card-header">
              <span className="eyebrow">
                <Icon name="layers" />
                Detected stack
              </span>
              <span className="verified-pill">Verified</span>
            </header>
            <code className="overview-stack-value">
              {overview.structural.stackLabel}
            </code>
            <p className="overview-stack-source">from frozen manifests</p>
          </section>
        )}

        <CoverageSummary
          coverage={overview.coverage}
          structural={overview.structural}
          loadError={changedFilesError}
          onOpenChangedFile={onOpenChangedFile}
        />

        <ChecksPanel checks={overview.checks} />
      </aside>
    </div>
  );
}
