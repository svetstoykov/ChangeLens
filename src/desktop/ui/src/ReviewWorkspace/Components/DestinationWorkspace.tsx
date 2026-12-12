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
import { countFindingsBySeverity } from "../Services/countFindingsBySeverity";
import {
  listRelatedTestsForArea,
  listUnexplainedRelatedTests,
} from "../Services/projectStructuralSummary";
import { isCodeViewTab } from "../Services/resolveCodeModeForFile";
import { CodeView } from "./CodeView";
import {
  DestinationHeader,
  type DestinationTabItem,
} from "./DestinationHeader";
import { EvidenceTab } from "./EvidenceTab";
import { ExplanationPanel } from "./ExplanationPanel";
import { FlowStrip } from "./FlowStrip";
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
  readonly isOverlayInspector: boolean;
  readonly onToggleExplanation: () => void;
  readonly onCloseExplanation: () => void;
  readonly onOpenMobileRail?: () => void;
  readonly selectedFile: RailFile | null;
  readonly diffLayout: DiffLayoutMode;
  readonly onDiffLayoutChange: (layout: DiffLayoutMode) => void;
  readonly fileContent: FilePairContent;
  readonly onRetryFileContent: () => void;
  readonly markers: readonly CodeMarker[];
  readonly activeMarkerId: string | null;
  readonly jumpRequest: CodeJumpRequest | null;
  readonly structural: ReadingStructure;
  readonly analyzedCommitNotCheckedOut: boolean;
  readonly onSelectMarker: (marker: CodeMarker) => void;
  readonly onCodeModeChange: (mode: CodeViewMode) => void;
  readonly onOpenTestFile: (path: string, line: number) => void;
}

function testFileCountForScope(
  structural: ReadingStructure,
  scope: TestsScope,
): number {
  if (
    structural.status === "notAnalyzed" ||
    structural.status === "noSupportedLanguages"
  ) {
    return 0;
  }
  switch (scope.kind) {
    case "area":
      return listRelatedTestsForArea(structural, scope.areaId).length;
    case "unexplained":
      return listUnexplainedRelatedTests(structural).length;
    case "all":
      return structural.relatedTests.files.length;
  }
}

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
  isOverlayInspector,
  onToggleExplanation,
  onCloseExplanation,
  onOpenMobileRail,
  selectedFile,
  diffLayout,
  onDiffLayoutChange,
  fileContent,
  onRetryFileContent,
  markers,
  activeMarkerId,
  jumpRequest,
  structural,
  analyzedCommitNotCheckedOut,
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

  const linkedTestFileCount = testFileCountForScope(structural, testsScope);
  const tabs: readonly DestinationTabItem[] = [
    { id: "keyChanges", label: "Key changes" },
    { id: "fullDiff", label: "Full diff" },
    { id: "fullFile", label: "Full file" },
    { id: "evidence", label: "Evidence" },
    {
      id: "tests",
      label:
        linkedTestFileCount > 0 ? `Tests (${linkedTestFileCount})` : "Tests",
    },
  ];

  const findingCounts =
    content.findings.length > 0
      ? countFindingsBySeverity(content.findings)
      : null;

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
    const currentIndex = tabs.findIndex((item) => item.id === tab);
    let nextIndex: number;
    if (event.key === "Home") {
      nextIndex = 0;
    } else if (event.key === "End") {
      nextIndex = tabs.length - 1;
    } else {
      const delta = event.key === "ArrowRight" ? 1 : -1;
      nextIndex = (currentIndex + delta + tabs.length) % tabs.length;
    }
    const nextTab = tabs[nextIndex]?.id;
    if (nextTab === undefined) return;
    onTab(nextTab);
    tabRefs.current[nextTab]?.focus();
  }

  return (
    <article
      className="destination-workspace"
      data-explanation={explanationOpen ? "open" : "closed"}
      data-overlay-inspector={isOverlayInspector ? "true" : undefined}
      aria-labelledby={reviewDestinationHeadingId}
    >
      <DestinationHeader
        context={content.context}
        title={content.title}
        tabs={tabs}
        activeTab={tab}
        tabDomId={tabDomId}
        panelId={panelId}
        drawerId={drawerId}
        tabRefs={tabRefs}
        explanationOpen={explanationOpen}
        findingCounts={findingCounts}
        onTab={onTab}
        onTabKeyDown={handleTabKeyDown}
        onToggleExplanation={onToggleExplanation}
        onOpenMobileRail={onOpenMobileRail}
      />

      {content.chips.length === 0 ? null : (
        <FlowStrip chips={content.chips} focus={focus} onFocus={onFocus} />
      )}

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
                  analyzedCommitNotCheckedOut={analyzedCommitNotCheckedOut}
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

        {explanationOpen && isOverlayInspector ? (
          <div
            className="explanation-backdrop"
            aria-hidden="true"
            onClick={onCloseExplanation}
          />
        ) : null}

        {explanationOpen ? (
          <aside
            className="explanation-drawer"
            id={drawerId}
            aria-label="Inspector"
          >
            <ExplanationPanel
              destination={destination}
              content={content}
              focus={focus}
              onFocus={onFocus}
              selectedFile={selectedFile}
              onClose={isOverlayInspector ? onCloseExplanation : undefined}
            />
          </aside>
        ) : null}
      </div>
    </article>
  );
}
