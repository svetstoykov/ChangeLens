import { useEffect, useMemo, useRef, useState } from "react";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { ActionError } from "../../Actions/Models/ActionError";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { AnalysisClient } from "../../Analysis/Interfaces/AnalysisClient";
import type { AnalysisRunSummary } from "../../Analysis/Models/AnalysisRunSummary";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { Icon } from "../../Visuals/Components/Icon";
import { useRunChangedFiles } from "../Hooks/useRunChangedFiles";
import type { ReviewDestination } from "../Models/ReviewDestination";
import type { ReviewNavigation } from "../Models/ReviewNavigation";
import { buildClaimQuoteIndex } from "../Services/buildClaimQuoteIndex";
import { projectReviewOverview } from "../Services/projectReviewOverview";
import { revealDestination } from "../Services/revealDestination";
import { AcrossTheChangeSection } from "./AcrossTheChangeSection";
import { AreaView } from "./AreaView";
import { ChangeOverview } from "./ChangeOverview";
import { ReviewRail } from "./ReviewRail";

export interface ReviewWorkspaceProps {
  readonly summary: AnalysisRunSummary;
  readonly model: ReadingModel;
  readonly analysisClient: AnalysisClient;
  readonly actionError: ActionError | null;
  readonly onDismissActionError: () => void;
  readonly onReturnToSetup: () => void;
}

const overviewNavigation: ReviewNavigation = {
  destination: { kind: "overview" },
  findingId: null,
};

export function ReviewWorkspace({
  summary,
  model,
  analysisClient,
  actionError,
  onDismissActionError,
  onReturnToSetup,
}: ReviewWorkspaceProps) {
  const [navigation, setNavigation] =
    useState<ReviewNavigation>(overviewNavigation);
  const contentRef = useRef<HTMLElement>(null);
  const changedFiles = useRunChangedFiles(analysisClient, summary.runId);
  const quoteIndex = useMemo(() => buildClaimQuoteIndex(model), [model]);
  const overview = useMemo(
    () =>
      projectReviewOverview(
        summary,
        model,
        quoteIndex,
        changedFiles.kind === "loaded" ? changedFiles.files : null,
      ),
    [summary, model, quoteIndex, changedFiles],
  );

  useEffect(() => {
    if (navigation === overviewNavigation || contentRef.current === null) {
      return;
    }
    revealDestination(contentRef.current, navigation.findingId);
  }, [navigation]);

  function navigate(
    destination: ReviewDestination,
    findingId: string | null = null,
  ): void {
    setNavigation({ destination, findingId });
  }

  const { destination } = navigation;
  const areaIndex =
    destination.kind === "area"
      ? model.areas.findIndex((area) => area.id === destination.areaId)
      : -1;
  const area = areaIndex === -1 ? undefined : model.areas[areaIndex];

  return (
    <section className="review-workspace" aria-labelledby="review-heading">
      <header className="review-header">
        <div className="review-heading">
          <p className="eyebrow">Change overview</p>
          <h2 id="review-heading">What changed and what to check</h2>
          {summary.terminal?.kind === "completedWithLimitations" ? (
            <p className="workspace-description">
              {summary.terminal.limitationCount} analysis{" "}
              {summary.terminal.limitationCount === 1 ? "step" : "steps"}{" "}
              finished with limitations; they are listed under what was and
              wasn&apos;t checked.
            </p>
          ) : null}
        </div>
        <section className="workspace-repository" aria-label="Analysed change">
          <span className="workspace-repository-icon">
            <Icon name="folder" />
          </span>
          <span className="workspace-repository-copy">
            <strong>{summary.repository.displayName}</strong>
            <code title={summary.repository.canonicalPath}>
              {summary.repository.canonicalPath}
            </code>
          </span>
          <span className="workspace-head" title={summary.comparison.target}>
            <Icon name="compare" />
            <code>{shortenTargetRef(summary.comparison.target)}</code>
          </span>
        </section>
        <div className="review-actions">
          <button type="button" onClick={onReturnToSetup}>
            <Icon name="currentChange" />
            Back to repository setup
          </button>
        </div>
      </header>
      {actionError === null ? null : (
        <ActionAlert error={actionError}>
          <button type="button" onClick={onDismissActionError}>
            Dismiss
          </button>
        </ActionAlert>
      )}
      <div className="review-body">
        <ReviewRail
          areaCards={overview.areaCards}
          acrossTheChangeCounts={overview.acrossTheChangeCounts}
          destination={destination}
          unexplainedFileCount={null}
          files={[]}
          selectedFilePath={null}
          onSelectFile={() => {}}
          onNavigate={(next) => navigate(next)}
        />
        <section
          ref={contentRef}
          className="review-content"
          tabIndex={-1}
          aria-label="Review content"
        >
          {area !== undefined ? (
            <AreaView
              key={area.id}
              area={area}
              number={areaIndex + 1}
              areaCount={model.areas.length}
              findings={overview.findingGroups.byAreaId.get(area.id) ?? []}
              quoteIndex={quoteIndex}
              previousArea={model.areas[areaIndex - 1] ?? null}
              nextArea={model.areas[areaIndex + 1] ?? null}
              onOpenArea={(areaId) => navigate({ kind: "area", areaId })}
            />
          ) : destination.kind === "acrossTheChange" ? (
            <AcrossTheChangeSection
              findings={overview.findingGroups.acrossTheChange}
              quoteIndex={quoteIndex}
            />
          ) : (
            <ChangeOverview
              overview={overview}
              quoteIndex={quoteIndex}
              changedFilesError={
                changedFiles.kind === "failed" ? changedFiles.error : null
              }
              onOpenArea={(areaId) => navigate({ kind: "area", areaId })}
              onOpenFinding={(finding) =>
                navigate(finding.destination, finding.id)
              }
            />
          )}
        </section>
      </div>
    </section>
  );
}
