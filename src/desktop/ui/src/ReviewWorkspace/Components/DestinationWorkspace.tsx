import { useId, useRef } from "react";
import type { KeyboardEvent } from "react";
import { reviewDestinationHeadingId } from "../Constants/reviewNavigationConstants";
import type { DestinationContent } from "../Models/DestinationContent";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { RailFile } from "../Models/RailFile";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import type { WorkspaceTab } from "../Models/WorkspaceTab";
import { DestinationHeader } from "./DestinationHeader";
import { EvidenceTab } from "./EvidenceTab";
import { ExplanationPanel } from "./ExplanationPanel";
import { TestsTab } from "./TestsTab";

export interface DestinationWorkspaceProps {
  readonly destination: WorkspaceDestination;
  readonly content: DestinationContent;
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
  readonly tab: WorkspaceTab;
  readonly onTab: (tab: WorkspaceTab) => void;
  readonly explanationOpen: boolean;
  readonly onToggleExplanation: () => void;
  readonly selectedFile: RailFile | null;
}

export function DestinationWorkspace({
  destination,
  content,
  focus,
  onFocus,
  tab,
  onTab,
  explanationOpen,
  onToggleExplanation,
  selectedFile,
}: DestinationWorkspaceProps) {
  const evidenceTabId = useId();
  const testsTabId = useId();
  const panelId = useId();
  const drawerId = useId();
  const evidenceTabRef = useRef<HTMLButtonElement>(null);
  const testsTabRef = useRef<HTMLButtonElement>(null);

  const activeTabId = tab === "evidence" ? evidenceTabId : testsTabId;

  function handleTabKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
    event.preventDefault();
    const nextTab: WorkspaceTab = tab === "evidence" ? "tests" : "evidence";
    onTab(nextTab);
    const nextTabRef = nextTab === "evidence" ? evidenceTabRef : testsTabRef;
    nextTabRef.current?.focus();
  }

  return (
    <article
      className="destination-workspace"
      data-explanation={explanationOpen ? "open" : "closed"}
      aria-labelledby={reviewDestinationHeadingId}
    >
      <DestinationHeader
        context={content.context}
        title={content.title}
        summary={content.summary}
        chips={content.chips}
        focus={focus}
        onFocus={onFocus}
      />
      <div className="destination-body">
        <section className="destination-center" aria-label="Code and evidence">
          <div className="workspace-tab-bar">
            <div
              className="workspace-tabs"
              role="tablist"
              aria-label="Destination content"
              onKeyDown={handleTabKeyDown}
            >
              <button
                ref={evidenceTabRef}
                type="button"
                role="tab"
                id={evidenceTabId}
                className="workspace-tab"
                aria-selected={tab === "evidence"}
                aria-controls={panelId}
                tabIndex={tab === "evidence" ? 0 : -1}
                onClick={() => onTab("evidence")}
              >
                Evidence
              </button>
              <button
                ref={testsTabRef}
                type="button"
                role="tab"
                id={testsTabId}
                className="workspace-tab"
                aria-selected={tab === "tests"}
                aria-controls={panelId}
                tabIndex={tab === "tests" ? 0 : -1}
                onClick={() => onTab("tests")}
              >
                Tests
              </button>
            </div>
            <button
              type="button"
              className="explanation-toggle"
              aria-expanded={explanationOpen}
              aria-controls={drawerId}
              onClick={onToggleExplanation}
            >
              {explanationOpen ? "Hide explanation" : "Show explanation"}
            </button>
          </div>
          <div
            className="workspace-tab-panel"
            role="tabpanel"
            id={panelId}
            aria-labelledby={activeTabId}
          >
            {tab === "evidence" ? (
              <EvidenceTab
                destination={destination}
                quotes={content.quotes}
                focus={focus}
                onFocus={onFocus}
                selectedFile={selectedFile}
              />
            ) : (
              <TestsTab />
            )}
          </div>
        </section>
        {explanationOpen ? (
          <aside
            className="explanation-drawer"
            id={drawerId}
            aria-label="Explanation"
          >
            <ExplanationPanel
              destination={destination}
              content={content}
              focus={focus}
              onFocus={onFocus}
              selectedFile={selectedFile}
            />
          </aside>
        ) : null}
      </div>
    </article>
  );
}
