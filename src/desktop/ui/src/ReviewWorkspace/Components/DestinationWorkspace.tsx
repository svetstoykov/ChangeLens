import { useId, useRef } from "react";
import type { KeyboardEvent } from "react";
import type { ReadingStructure } from "../../Analysis/Models/ReadingStructure";
import { reviewDestinationHeadingId } from "../Constants/reviewNavigationConstants";
import type { CodeJumpRequest } from "../Models/CodeJumpRequest";
import type { CodeMarker } from "../Models/CodeMarker";
import type { CodeViewMode } from "../Models/CodeViewMode";
import type { DestinationContent } from "../Models/DestinationContent";
import type { DiffLayoutMode } from "../Models/DiffLayoutMode";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { FilePairContent } from "../Models/FilePairContent";
import type { RailFile } from "../Models/RailFile";
import type { TestsScope } from "../Models/TestsScope";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import type { WorkspaceTab } from "../Models/WorkspaceTab";
import { isCodeViewTab } from "../Services/resolveCodeModeForFile";
import { CodeView } from "./CodeView";
import { DestinationHeader } from "./DestinationHeader";
import { EvidenceTab } from "./EvidenceTab";
import { ExplanationPanel } from "./ExplanationPanel";
import { TestsTab } from "./TestsTab";

export interface DestinationWorkspaceProps {
  readonly runId: string;
  readonly repositoryPath: string;
  readonly destination: WorkspaceDestination;
  readonly content: DestinationContent;
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
  readonly tab: WorkspaceTab;
  readonly onTab: (tab: WorkspaceTab) => void;
  readonly explanationOpen: boolean;
  readonly onToggleExplanation: () => void;
  readonly selectedFile: RailFile | null;
  readonly diffLayout: DiffLayoutMode;
  readonly onDiffLayoutChange: (layout: DiffLayoutMode) => void;
  readonly fileContent: FilePairContent;
  readonly onRetryFileContent: () => void;
  readonly markers: readonly CodeMarker[];
  readonly activeMarkerId: string | null;
  readonly jumpRequest: CodeJumpRequest | null;
  readonly structural: ReadingStructure;
  readonly onSelectMarker: (marker: CodeMarker) => void;
  readonly onCodeModeChange: (mode: CodeViewMode) => void;
  readonly onOpenTestFile: (path: string, line: number) => void;
}

const tabOrder: readonly {
  readonly id: WorkspaceTab;
  readonly label: string;
}[] = [
  { id: "keyChanges", label: "Key changes" },
  { id: "fullDiff", label: "Full diff" },
  { id: "fullFile", label: "Full file" },
  { id: "evidence", label: "Evidence" },
  { id: "tests", label: "Tests" },
];

export function DestinationWorkspace({
  runId,
  repositoryPath,
  destination,
  content,
  focus,
  onFocus,
  tab,
  onTab,
  explanationOpen,
  onToggleExplanation,
  selectedFile,
  diffLayout,
  onDiffLayoutChange,
  fileContent,
  onRetryFileContent,
  markers,
  activeMarkerId,
  jumpRequest,
  structural,
  onSelectMarker,
  onCodeModeChange,
  onOpenTestFile,
}: DestinationWorkspaceProps) {
  const tabIdPrefix = useId();
  const panelId = useId();
  const drawerId = useId();
  const tabRefs = useRef<
    Partial<Record<WorkspaceTab, HTMLButtonElement | null>>
  >({});

  const tabDomId = (id: WorkspaceTab): string => `${tabIdPrefix}-${id}`;
  const isCodeTab = isCodeViewTab(tab);
  const testsScope: TestsScope =
    destination.kind === "area"
      ? { kind: "area", areaId: destination.areaId }
      : destination.kind === "unexplainedFiles"
        ? { kind: "unexplained" }
        : { kind: "all" };

  function handleTabKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (
      event.key !== "ArrowLeft" &&
      event.key !== "ArrowRight" &&
      event.key !== "Home" &&
      event.key !== "End"
    ) {
      return;
    }
    event.preventDefault();
    const currentIndex = tabOrder.findIndex((item) => item.id === tab);
    let nextIndex: number;
    if (event.key === "Home") {
      nextIndex = 0;
    } else if (event.key === "End") {
      nextIndex = tabOrder.length - 1;
    } else {
      const delta = event.key === "ArrowRight" ? 1 : -1;
      nextIndex = (currentIndex + delta + tabOrder.length) % tabOrder.length;
    }
    const nextTab = tabOrder[nextIndex]?.id;
    if (nextTab === undefined) return;
    onTab(nextTab);
    tabRefs.current[nextTab]?.focus();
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
      <div className="workspace-tab-bar">
        <div
          className="workspace-tabs"
          role="tablist"
          aria-label="Destination content"
          onKeyDown={handleTabKeyDown}
        >
          {tabOrder.map((item) => {
            const isSelected = tab === item.id;
            return (
              <button
                key={item.id}
                ref={(element) => {
                  tabRefs.current[item.id] = element;
                }}
                type="button"
                role="tab"
                id={tabDomId(item.id)}
                className="workspace-tab"
                aria-selected={isSelected}
                aria-controls={panelId}
                tabIndex={isSelected ? 0 : -1}
                onClick={() => onTab(item.id)}
              >
                {item.label}
              </button>
            );
          })}
        </div>
        <button
          type="button"
          className="explanation-toggle"
          aria-expanded={explanationOpen}
          aria-controls={explanationOpen ? drawerId : undefined}
          onClick={onToggleExplanation}
        >
          {explanationOpen ? "Hide explanation" : "Show explanation"}
        </button>
      </div>
      <div className="destination-body">
        <section className="destination-center" aria-label="Code and evidence">
          <div
            className="workspace-tab-panel"
            data-view={isCodeTab ? "code" : tab}
            role="tabpanel"
            id={panelId}
            aria-labelledby={tabDomId(tab)}
            tabIndex={0}
          >
            {isCodeTab ? (
              selectedFile !== null ? (
                <CodeView
                  runId={runId}
                  repositoryPath={repositoryPath}
                  path={selectedFile.path}
                  previousPath={selectedFile.previousPath}
                  fileStatus={selectedFile.status}
                  isChangedFile={selectedFile.changed}
                  isUnexplained={selectedFile.unexplained}
                  mode={tab}
                  diffLayout={diffLayout}
                  content={fileContent}
                  markers={markers}
                  activeMarkerId={activeMarkerId}
                  jumpRequest={jumpRequest}
                  hasEvidenceQuotes={content.quotes.length > 0}
                  onModeChange={onCodeModeChange}
                  onDiffLayoutChange={onDiffLayoutChange}
                  onSelectMarker={onSelectMarker}
                  onRetryLoad={onRetryFileContent}
                  onOpenEvidenceTab={() => {
                    onFocus({ kind: "file", path: selectedFile.path });
                    onTab("evidence");
                    tabRefs.current.evidence?.focus();
                  }}
                />
              ) : (
                <p className="unknown-state">
                  No files are linked to this section.
                </p>
              )
            ) : tab === "evidence" ? (
              <EvidenceTab
                destination={destination}
                quotes={content.quotes}
                focus={focus}
                onFocus={onFocus}
                selectedFile={selectedFile}
              />
            ) : (
              <TestsTab
                structural={structural}
                scope={testsScope}
                onOpenTest={onOpenTestFile}
              />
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
