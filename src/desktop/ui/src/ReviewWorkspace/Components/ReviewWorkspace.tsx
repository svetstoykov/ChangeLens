import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import type { MouseEvent } from "react";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { ActionError } from "../../Actions/Models/ActionError";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { AnalysisClient } from "../../Analysis/Interfaces/AnalysisClient";
import type { AnalysisRunSummary } from "../../Analysis/Models/AnalysisRunSummary";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { Icon } from "../../Visuals/Components/Icon";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import { useRunChangedFiles } from "../Hooks/useRunChangedFiles";
import type { DestinationScroll } from "../Models/DestinationScroll";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { RailFile } from "../Models/RailFile";
import type { ReviewDestination } from "../Models/ReviewDestination";
import type { ReviewNavigation } from "../Models/ReviewNavigation";
import type { WorkspaceTab } from "../Models/WorkspaceTab";
import { buildClaimQuoteIndex } from "../Services/buildClaimQuoteIndex";
import { captureDestinationScroll } from "../Services/captureDestinationScroll";
import { destinationKey } from "../Services/destinationKey";
import { isTextEntryTarget } from "../Services/isTextEntryTarget";
import { listRailDestinations } from "../Services/listRailDestinations";
import { projectDestination } from "../Services/projectDestination";
import { projectReviewOverview } from "../Services/projectReviewOverview";
import {
  restoreDestinationDrawerScroll,
  restoreDestinationScroll,
} from "../Services/restoreDestinationScroll";
import { revealDestination } from "../Services/revealDestination";
import { ChangeOverview } from "./ChangeOverview";
import { DestinationWorkspace } from "./DestinationWorkspace";
import { ReviewRail } from "./ReviewRail";

export interface ReviewWorkspaceProps {
  readonly summary: AnalysisRunSummary;
  readonly model: ReadingModel;
  readonly analysisClient: AnalysisClient;
  readonly actionError: ActionError | null;
  readonly onDismissActionError: () => void;
  readonly onReturnToSetup: () => void;
}

const overviewDestination: ReviewDestination = { kind: "overview" };

const overviewNavigation: ReviewNavigation = {
  destination: overviewDestination,
  findingId: null,
};

const allEvidence: EvidenceFocus = { kind: "all" };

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
  const [focusByDestination, setFocusByDestination] = useState<
    ReadonlyMap<string, EvidenceFocus>
  >(() => new Map());
  const [tab, setTab] = useState<WorkspaceTab>("evidence");
  const [explanationOpen, setExplanationOpen] = useState(true);
  const workspaceRef = useRef<HTMLElement>(null);
  const contentRef = useRef<HTMLElement>(null);
  const bodyRef = useRef<HTMLDivElement>(null);
  const clickedBodyControlRef = useRef<HTMLElement | null>(null);
  const returnFocusRef = useRef<HTMLElement | null>(null);
  const overviewScrollTopRef = useRef(0);
  const wasExplanationOpenRef = useRef(explanationOpen);
  const scrollByDestinationRef = useRef(new Map<string, DestinationScroll>());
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
  const railDestinations = useMemo(
    () => listRailDestinations(model, overview),
    [model, overview],
  );

  const { destination } = navigation;
  const content = useMemo(
    () =>
      destination.kind === "overview"
        ? null
        : projectDestination(destination, model, overview, quoteIndex),
    [destination, model, overview, quoteIndex],
  );
  const focus =
    focusByDestination.get(destinationKey(destination)) ?? allEvidence;
  const selectedFilePath = focus.kind === "file" ? focus.path : null;
  const selectedFile =
    content?.files.find((file) => file.path === selectedFilePath) ?? null;
  const unexplainedFileCount =
    overview.coverage.unexplained === null
      ? null
      : overview.coverage.unexplained.reduce(
          (count, group) => count + group.files.length,
          0,
        );

  const showEvidence = useCallback(
    (target: ReviewDestination, next: EvidenceFocus): void => {
      setFocusByDestination((current) =>
        new Map(current).set(destinationKey(target), next),
      );
      setTab("evidence");
    },
    [],
  );

  const navigate = useCallback(
    (next: ReviewDestination, findingId: string | null = null): void => {
      const contentElement = contentRef.current;
      if (destination.kind === "overview" && next.kind !== "overview") {
        const active = document.activeElement;
        returnFocusRef.current =
          clickedBodyControlRef.current ??
          (active instanceof HTMLElement &&
          bodyRef.current?.contains(active) === true
            ? active
            : null);
        clickedBodyControlRef.current = null;
        if (contentElement !== null) {
          overviewScrollTopRef.current = contentElement.scrollTop;
        }
      } else if (destination.kind !== "overview" && contentElement !== null) {
        const currentKey = destinationKey(destination);
        scrollByDestinationRef.current.set(
          currentKey,
          captureDestinationScroll(
            contentElement,
            scrollByDestinationRef.current.get(currentKey),
          ),
        );
      }
      if (findingId !== null) {
        setExplanationOpen(true);
        showEvidence(next, {
          kind: "claim",
          claimId: `${findingClaimIdPrefix}${findingId}`,
        });
      }
      setNavigation({ destination: next, findingId });
    },
    [destination, showEvidence],
  );

  useEffect(() => {
    const contentElement = contentRef.current;
    if (navigation === overviewNavigation || contentElement === null) return;
    if (navigation.destination.kind === "overview") {
      contentElement.scrollTop = overviewScrollTopRef.current;
      const target = returnFocusRef.current;
      if (target !== null && target.isConnected) {
        target.focus({ preventScroll: true });
      } else {
        contentElement.focus({ preventScroll: true });
      }
      return;
    }
    contentElement.scrollTop = 0;
    const saved =
      navigation.findingId === null
        ? scrollByDestinationRef.current.get(
            destinationKey(navigation.destination),
          )
        : undefined;
    revealDestination(contentElement, navigation.findingId);
    if (saved !== undefined) restoreDestinationScroll(contentElement, saved);
  }, [navigation]);

  useEffect(() => {
    const wasOpen = wasExplanationOpenRef.current;
    wasExplanationOpenRef.current = explanationOpen;
    if (
      wasOpen ||
      !explanationOpen ||
      navigation.destination.kind === "overview" ||
      navigation.findingId !== null
    ) {
      return;
    }
    const contentElement = contentRef.current;
    if (contentElement === null) return;
    const saved = scrollByDestinationRef.current.get(
      destinationKey(navigation.destination),
    );
    if (saved !== undefined) {
      restoreDestinationDrawerScroll(contentElement, saved.drawer);
    }
  }, [explanationOpen, navigation]);

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent): void {
      const workspace = workspaceRef.current;
      if (
        workspace === null ||
        event.defaultPrevented ||
        event.altKey ||
        event.ctrlKey ||
        event.metaKey ||
        workspace.getClientRects().length === 0 ||
        isTextEntryTarget(event.target) ||
        document.querySelector("dialog[open]") !== null
      ) {
        return;
      }
      const active = document.activeElement;
      if (active !== null && active !== document.body) {
        if (!workspace.contains(active)) return;
      }
      if (event.key === "Escape") {
        if (destination.kind === "overview") return;
        event.preventDefault();
        navigate(overviewDestination);
        return;
      }
      if (event.key !== "[" && event.key !== "]") return;
      const order = [overviewDestination, ...railDestinations];
      const currentKey = destinationKey(destination);
      const index = order.findIndex(
        (item) => destinationKey(item) === currentKey,
      );
      const next = order[index + (event.key === "]" ? 1 : -1)];
      if (next === undefined) return;
      event.preventDefault();
      navigate(next);
    }
    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [destination, railDestinations, navigate]);

  function selectFile(file: RailFile): void {
    showEvidence(destination, { kind: "file", path: file.path });
  }

  function toggleExplanation(): void {
    const contentElement = contentRef.current;
    if (
      explanationOpen &&
      destination.kind !== "overview" &&
      contentElement !== null
    ) {
      const currentKey = destinationKey(destination);
      scrollByDestinationRef.current.set(
        currentKey,
        captureDestinationScroll(
          contentElement,
          scrollByDestinationRef.current.get(currentKey),
        ),
      );
    }
    setExplanationOpen((open) => !open);
  }

  function rememberClickedBodyControl(event: MouseEvent<HTMLElement>): void {
    clickedBodyControlRef.current =
      event.target instanceof Element
        ? event.target.closest<HTMLElement>("button, a[href]")
        : null;
  }

  function clearClickedBodyControl(): void {
    clickedBodyControlRef.current = null;
  }

  return (
    <section
      ref={workspaceRef}
      className="review-workspace"
      aria-labelledby="review-heading"
      data-destination={
        destination.kind !== "overview" && content !== null
          ? "workspace"
          : "overview"
      }
    >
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
      <div
        ref={bodyRef}
        className="review-body"
        onClickCapture={rememberClickedBodyControl}
        onClick={clearClickedBodyControl}
      >
        <ReviewRail
          areaCards={overview.areaCards}
          acrossTheChangeCounts={overview.acrossTheChangeCounts}
          destination={destination}
          unexplainedFileCount={unexplainedFileCount}
          files={content?.files ?? []}
          selectedFilePath={selectedFilePath}
          onSelectFile={selectFile}
          onNavigate={(next) => navigate(next)}
        />
        <section
          ref={contentRef}
          className="review-content"
          tabIndex={-1}
          aria-label="Review content"
        >
          {destination.kind !== "overview" && content !== null ? (
            <DestinationWorkspace
              key={destinationKey(destination)}
              destination={destination}
              content={content}
              focus={focus}
              onFocus={(next) => showEvidence(destination, next)}
              tab={tab}
              onTab={setTab}
              explanationOpen={explanationOpen}
              onToggleExplanation={toggleExplanation}
              selectedFile={selectedFile}
            />
          ) : null}
          <div
            className="review-overview"
            hidden={destination.kind !== "overview" && content !== null}
          >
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
          </div>
        </section>
      </div>
    </section>
  );
}
