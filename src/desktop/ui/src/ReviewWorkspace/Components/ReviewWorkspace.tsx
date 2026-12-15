import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import type { MouseEvent } from "react";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { ActionError } from "../../Actions/Models/ActionError";
import type { ComparisonClient } from "../../Comparisons/Interfaces/ComparisonClient";
import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisClient } from "../../Analysis/Interfaces/AnalysisClient";
import type { AnalysisRunSummary } from "../../Analysis/Models/AnalysisRunSummary";
import type { ReadingCitation } from "../../Analysis/Models/ReadingCitation";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingRelatedTestFile } from "../../Analysis/Models/ReadingRelatedTestFile";
import { Icon } from "../../Visuals/Components/Icon";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import { useRunChangedFiles } from "../Hooks/useRunChangedFiles";
import { useRunFileContent } from "../Hooks/useRunFileContent";
import { useRunFreshness } from "../Hooks/useRunFreshness";
import type { CitationSymbolSummary } from "../Models/CitationSymbolSummary";
import type { CodeJumpRequest } from "../Models/CodeJumpRequest";
import type { CodeMarker } from "../Models/CodeMarker";
import type { CodeViewMode } from "../Models/CodeViewMode";
import type { DestinationCodeState } from "../Models/DestinationCodeState";
import type { DestinationContent } from "../Models/DestinationContent";
import type { DestinationScroll } from "../Models/DestinationScroll";
import type { DiffLayoutMode } from "../Models/DiffLayoutMode";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { OverviewChangedFile } from "../Models/OverviewChangedFile";
import type { RailFile } from "../Models/RailFile";
import type { ReviewDestination } from "../Models/ReviewDestination";
import type { ReviewNavigation } from "../Models/ReviewNavigation";
import type { TriageFinding } from "../Models/TriageFinding";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import type { WorkspaceTab } from "../Models/WorkspaceTab";
import {
  buildCitationSymbolIndex,
  symbolForCitation,
} from "../Services/buildCitationSymbolIndex";
import { buildClaimQuoteIndex } from "../Services/buildClaimQuoteIndex";
import { captureDestinationScroll } from "../Services/captureDestinationScroll";
import { destinationKey } from "../Services/destinationKey";
import { explanationEntryAnchorId } from "../Services/explanationEntryAnchorId";
import { findingAnchorId } from "../Services/findingAnchorId";
import { isTextEntryTarget } from "../Services/isTextEntryTarget";
import { listRailDestinations } from "../Services/listRailDestinations";
import { disposeRunMonacoModels } from "../Services/loadMonacoRuntime";
import { projectDestination } from "../Services/projectDestination";
import {
  findDefaultDestinationFile,
  projectDestinationMarkers,
  resolveMarkerForFocus,
} from "../Services/projectDestinationMarkers";
import { projectReviewOverview } from "../Services/projectReviewOverview";
import { listUnexplainedRelatedTests } from "../Services/projectStructuralSummary";
import {
  isCodeViewTab,
  resolveCodeModeForFile,
  resolveCodeModeForJump,
} from "../Services/resolveCodeModeForFile";
import {
  restoreDestinationDrawerScroll,
  restoreDestinationScroll,
} from "../Services/restoreDestinationScroll";
import { revealDestination } from "../Services/revealDestination";
import { ChangeOverview } from "./ChangeOverview";
import { DestinationWorkspace } from "./DestinationWorkspace";
import { ReviewRail } from "./ReviewRail";
import { StaleRunBanner } from "./StaleRunBanner";

export interface ReviewWorkspaceProps {
  readonly summary: AnalysisRunSummary;
  readonly model: ReadingModel;
  readonly analysisClient: AnalysisClient;
  readonly comparisonClient: ComparisonClient;
  readonly analyzedCommitNotCheckedOut: boolean;
  readonly actionError: ActionError | null;
  readonly onDismissActionError: () => void;
  readonly onRunAnalysisAgain: () => void;
}

interface DrawerAnchorRequest {
  readonly sequence: number;
  readonly elementId: string;
}

const overviewDestination: ReviewDestination = { kind: "overview" };

const overviewNavigation: ReviewNavigation = {
  destination: overviewDestination,
  findingId: null,
};

const allEvidence: EvidenceFocus = { kind: "all" };

const emptyCodeModeMap: ReadonlyMap<string, CodeViewMode> = new Map();

const defaultDestinationCodeState: DestinationCodeState = {
  selectedFilePath: null,
  tab: null,
  codeModeByFile: emptyCodeModeMap,
  diffLayout: "sideBySide",
  activeMarkerId: null,
};

function anchorIdForMarker(marker: CodeMarker): string {
  return marker.kind === "claim"
    ? explanationEntryAnchorId(marker.entryKey)
    : findingAnchorId(marker.findingId);
}

function railFileForTest(
  test: ReadingRelatedTestFile,
  changedFiles: readonly AnalysisChangedFile[] | null,
): RailFile {
  const changed = changedFiles?.find((file) => file.path === test.path);
  return {
    key: test.path,
    path: test.path,
    previousPath: changed?.previousPath ?? null,
    status: changed?.status ?? "unchanged",
    changed: changed !== undefined,
    withheld: changed?.withheld ?? false,
    unexplained: test.areaIds.length === 0,
    note: "Linked test file",
    details: [],
  };
}

function markerForCitation(
  citation: ReadingCitation,
  symbol: CitationSymbolSummary | null,
): CodeMarker {
  return {
    id: `evidence:${citation.claimId}:${citation.nodeId}`,
    kind: "claim",
    number: 1,
    entryKey: `evidence:${citation.claimId}:${citation.nodeId}`,
    path: citation.path,
    side: citation.side,
    startLine: citation.startLine,
    endLine: citation.endLine,
    focusRanges:
      citation.focus.length > 0
        ? citation.focus.map((range) => ({
            startLine: range.startLine,
            endLine: range.endLine,
          }))
        : [{ startLine: citation.startLine, endLine: citation.endLine }],
    title: "Quoted evidence",
    focus: {
      kind: "claim",
      claimId: citation.claimId,
      nodeId: citation.nodeId,
    },
    symbolLabel: symbol?.label ?? null,
    symbolStartLine: symbol?.startLine ?? null,
  };
}

function markerForTest(path: string, line: number): CodeMarker {
  return {
    id: `test:${path}:${line}`,
    kind: "claim",
    number: 1,
    entryKey: `test:${path}:${line}`,
    path,
    side: "after",
    startLine: line,
    endLine: line,
    focusRanges: [{ startLine: line, endLine: line }],
    title: `Linked test at ${path}:${line}`,
    focus: { kind: "file", path },
    symbolLabel: null,
    symbolStartLine: null,
  };
}

export function ReviewWorkspace({
  summary,
  model,
  analysisClient,
  comparisonClient,
  analyzedCommitNotCheckedOut,
  actionError,
  onDismissActionError,
  onRunAnalysisAgain,
}: ReviewWorkspaceProps) {
  const [navigation, setNavigation] =
    useState<ReviewNavigation>(overviewNavigation);
  const [focusByDestination, setFocusByDestination] = useState<
    ReadonlyMap<string, EvidenceFocus>
  >(() => new Map());
  const [codeStateByDestination, setCodeStateByDestination] = useState<
    ReadonlyMap<string, DestinationCodeState>
  >(() => new Map());
  const [isOverlayInspector, setIsOverlayInspector] = useState(
    () => typeof window !== "undefined" && window.innerWidth <= 1200,
  );
  const [explanationOpen, setExplanationOpen] = useState(
    () => typeof window === "undefined" || window.innerWidth > 1200,
  );
  const [mobileRailOpen, setMobileRailOpen] = useState(false);
  const [jumpRequest, setJumpRequest] = useState<CodeJumpRequest | null>(null);
  const [drawerAnchor, setDrawerAnchor] = useState<DrawerAnchorRequest | null>(
    null,
  );
  const workspaceRef = useRef<HTMLElement>(null);
  const contentRef = useRef<HTMLElement>(null);
  const bodyRef = useRef<HTMLDivElement>(null);
  const clickedBodyControlRef = useRef<HTMLElement | null>(null);
  const returnFocusRef = useRef<HTMLElement | null>(null);
  const overviewScrollTopRef = useRef(0);
  const wasExplanationOpenRef = useRef(explanationOpen);
  const scrollByDestinationRef = useRef(new Map<string, DestinationScroll>());
  const jumpSequenceRef = useRef(0);
  const drawerAnchorSequenceRef = useRef(0);

  const runFreshness = useRunFreshness(comparisonClient, summary);
  const changedFiles = useRunChangedFiles(analysisClient, summary.runId);
  const changedFilesList =
    changedFiles.kind === "loaded" ? changedFiles.files : null;
  const quoteIndex = useMemo(() => buildClaimQuoteIndex(model), [model]);
  const overview = useMemo(
    () => projectReviewOverview(summary, model, quoteIndex, changedFilesList),
    [summary, model, quoteIndex, changedFilesList],
  );
  const railDestinations = useMemo(
    () => listRailDestinations(model, overview),
    [model, overview],
  );

  const { destination } = navigation;
  const currentDestKey = destinationKey(destination);
  const content = useMemo(
    () =>
      destination.kind === "overview"
        ? null
        : projectDestination(
            destination,
            model,
            overview,
            quoteIndex,
            changedFilesList,
          ),
    [destination, model, overview, quoteIndex, changedFilesList],
  );
  const markers = useMemo(
    () =>
      content === null
        ? []
        : projectDestinationMarkers(content, model, changedFilesList),
    [content, model, changedFilesList],
  );
  const citationSymbolIndex = useMemo(
    () => buildCitationSymbolIndex(model),
    [model],
  );
  const relatedTestRailFiles = useMemo(() => {
    const files = new Map<string, RailFile>();
    for (const test of model.structural.relatedTests.files) {
      files.set(test.path, railFileForTest(test, changedFilesList));
    }
    return files;
  }, [model, changedFilesList]);
  const relatedTestPaths = useMemo(
    () => new Set(model.structural.relatedTests.files.map((file) => file.path)),
    [model],
  );

  const destCodeState =
    codeStateByDestination.get(currentDestKey) ?? defaultDestinationCodeState;
  const focus = focusByDestination.get(currentDestKey) ?? allEvidence;
  const selectedContentFile =
    content === null
      ? undefined
      : content.files.find(
          (file) => file.path === destCodeState.selectedFilePath,
        );
  const selectedTestFile =
    selectedContentFile === undefined && destCodeState.selectedFilePath !== null
      ? relatedTestRailFiles.get(destCodeState.selectedFilePath)
      : undefined;
  const selectedFile =
    content === null
      ? null
      : (selectedContentFile ??
        selectedTestFile ??
        findDefaultDestinationFile(content.files));
  const selectedFilePath = selectedFile?.path ?? null;
  const activeTab: WorkspaceTab =
    destCodeState.tab !== null
      ? destCodeState.tab
      : selectedFile !== null
        ? resolveCodeModeForFile(selectedFile, destCodeState.codeModeByFile)
        : "evidence";
  const activeDiffLayout: DiffLayoutMode = destCodeState.diffLayout;
  const activeMarkerId: string | null = destCodeState.activeMarkerId;

  const { content: fileContent, retry: retryFileContent } = useRunFileContent(
    analysisClient,
    summary.runId,
    destination.kind === "overview" ? null : selectedFile,
    model.citations,
    relatedTestPaths,
  );

  const unexplainedChangedFileCount =
    overview.coverage.unexplained === null
      ? null
      : overview.coverage.unexplained.reduce(
          (count, group) => count + group.files.length,
          0,
        );
  const knownUnexplainedPaths = new Set(
    (overview.coverage.unexplained ?? []).flatMap((group) =>
      group.files.map((file) => file.path),
    ),
  );
  const unexplainedTestCount = listUnexplainedRelatedTests(
    model.structural,
  ).filter((file) => !knownUnexplainedPaths.has(file.path)).length;
  const unexplainedFileCount =
    unexplainedChangedFileCount === null
      ? unexplainedTestCount > 0
        ? unexplainedTestCount
        : null
      : unexplainedChangedFileCount + unexplainedTestCount;

  useEffect(() => {
    const mediaQuery = window.matchMedia("(max-width: 1200px)");
    function handleChange(event: MediaQueryListEvent): void {
      setIsOverlayInspector(event.matches);
      if (event.matches) {
        setExplanationOpen(false);
      }
    }
    mediaQuery.addEventListener("change", handleChange);
    return () => mediaQuery.removeEventListener("change", handleChange);
  }, []);

  useEffect(() => {
    const currentRunId = summary.runId;
    return () => {
      // React runs this cleanup before the code view's on unmount; deferring
      // lets the diff editor release the run's models before they are disposed.
      queueMicrotask(() => disposeRunMonacoModels(currentRunId));
    };
  }, [summary.runId]);

  const updateCodeState = useCallback(
    (
      target: ReviewDestination,
      updater: (current: DestinationCodeState) => DestinationCodeState,
    ): void => {
      const key = destinationKey(target);
      setCodeStateByDestination((current) => {
        const existing = current.get(key) ?? defaultDestinationCodeState;
        return new Map(current).set(key, updater(existing));
      });
    },
    [],
  );

  const requestDrawerScroll = useCallback((elementId: string): void => {
    drawerAnchorSequenceRef.current += 1;
    setDrawerAnchor({
      sequence: drawerAnchorSequenceRef.current,
      elementId,
    });
  }, []);

  const jumpToMarker = useCallback(
    (
      target: WorkspaceDestination,
      targetContent: DestinationContent,
      marker: CodeMarker,
      scrollDrawer: boolean,
    ): void => {
      const targetKey = destinationKey(target);
      const targetFile =
        targetContent.files.find((file) => file.path === marker.path) ?? null;

      setFocusByDestination((current) =>
        new Map(current).set(targetKey, marker.focus),
      );
      updateCodeState(target, (current) => {
        const sameFile = current.selectedFilePath === marker.path;
        const currentMode =
          sameFile && current.tab !== null && isCodeViewTab(current.tab)
            ? current.tab
            : (current.codeModeByFile.get(marker.path) ?? null);
        const nextMode = resolveCodeModeForJump(
          targetFile,
          marker,
          currentMode,
        );
        const nextModes = new Map(current.codeModeByFile);
        nextModes.set(marker.path, nextMode);
        return {
          ...current,
          selectedFilePath: marker.path,
          tab: nextMode,
          codeModeByFile: nextModes,
          activeMarkerId: marker.id,
        };
      });

      jumpSequenceRef.current += 1;
      setJumpRequest({ sequence: jumpSequenceRef.current, marker });

      if (scrollDrawer) {
        requestDrawerScroll(anchorIdForMarker(marker));
      }
    },
    [updateCodeState, requestDrawerScroll],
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
      }
      setNavigation({ destination: next, findingId });
    },
    [destination],
  );

  const handleOpenFinding = useCallback(
    (finding: TriageFinding): void => {
      const target = finding.destination;
      if (target.kind !== "overview") {
        const targetContent = projectDestination(
          target,
          model,
          overview,
          quoteIndex,
          changedFilesList,
        );
        if (targetContent !== null) {
          const targetMarkers = projectDestinationMarkers(
            targetContent,
            model,
            changedFilesList,
          );
          const findingFocus: EvidenceFocus = {
            kind: "claim",
            claimId: `${findingClaimIdPrefix}${finding.id}`,
          };
          const marker = resolveMarkerForFocus(targetMarkers, findingFocus);
          if (marker !== null) {
            jumpToMarker(target, targetContent, marker, false);
          } else {
            setFocusByDestination((current) =>
              new Map(current).set(destinationKey(target), findingFocus),
            );
            updateCodeState(target, (current) => ({
              ...current,
              tab: "evidence",
              activeMarkerId: null,
            }));
          }
        }
      }
      navigate(target, finding.id);
    },
    [
      model,
      overview,
      quoteIndex,
      changedFilesList,
      jumpToMarker,
      updateCodeState,
      navigate,
    ],
  );

  const handleOpenChangedFile = useCallback(
    (file: OverviewChangedFile): void => {
      const target = file.targetDestination;
      const targetKey = destinationKey(target);
      setFocusByDestination((current) =>
        new Map(current).set(targetKey, { kind: "file", path: file.path }),
      );
      updateCodeState(target, (current) => {
        const nextMode = current.codeModeByFile.get(file.path) ?? "keyChanges";
        const nextModes = new Map(current.codeModeByFile);
        nextModes.set(file.path, nextMode);
        return {
          ...current,
          selectedFilePath: file.path,
          tab: nextMode,
          codeModeByFile: nextModes,
          activeMarkerId: null,
        };
      });
      navigate(target);
    },
    [updateCodeState, navigate],
  );

  const handleOpenTestFile = useCallback(
    (path: string, line: number): void => {
      if (destination.kind === "overview") return;
      const testFile =
        relatedTestRailFiles.get(path) ??
        content?.files.find((file) => file.path === path) ??
        null;
      if (testFile === null) return;
      const marker = markerForTest(path, line);
      const nextMode: CodeViewMode = testFile.changed
        ? "keyChanges"
        : "fullFile";
      updateCodeState(destination, (current) => {
        const nextModes = new Map(current.codeModeByFile);
        nextModes.set(path, nextMode);
        return {
          ...current,
          selectedFilePath: path,
          tab: nextMode,
          codeModeByFile: nextModes,
          activeMarkerId: marker.id,
        };
      });
      jumpSequenceRef.current += 1;
      setJumpRequest({ sequence: jumpSequenceRef.current, marker });
    },
    [destination, content, relatedTestRailFiles, updateCodeState],
  );

  const handleFocus = useCallback(
    (nextFocus: EvidenceFocus): void => {
      if (destination.kind === "overview" || content === null) return;
      const targetKey = destinationKey(destination);
      setFocusByDestination((current) =>
        new Map(current).set(targetKey, nextFocus),
      );
      if (nextFocus.kind === "all") {
        updateCodeState(destination, (current) => ({
          ...current,
          activeMarkerId: null,
        }));
        return;
      }
      if (nextFocus.kind === "file") {
        const targetFile =
          content.files.find((file) => file.path === nextFocus.path) ?? null;
        if (targetFile !== null) {
          updateCodeState(destination, (current) => {
            const previousFile =
              content.files.find(
                (item) => item.path === current.selectedFilePath,
              ) ?? null;
            const inheritCurrentMode =
              (previousFile === null || previousFile.changed) &&
              current.tab !== null &&
              isCodeViewTab(current.tab);
            const currentCodeMode = inheritCurrentMode ? current.tab : null;
            const nextMode = resolveCodeModeForFile(
              targetFile,
              current.codeModeByFile,
              currentCodeMode,
            );
            const nextModes = new Map(current.codeModeByFile);
            nextModes.set(targetFile.path, nextMode);
            return {
              ...current,
              selectedFilePath: targetFile.path,
              tab: nextMode,
              codeModeByFile: nextModes,
              activeMarkerId: null,
            };
          });
        }
        return;
      }
      const marker = resolveMarkerForFocus(markers, nextFocus);
      if (marker !== null) {
        jumpToMarker(destination, content, marker, false);
        return;
      }
      if (nextFocus.kind === "claim" && nextFocus.nodeId !== undefined) {
        const citation = model.citations.find(
          (item) =>
            item.claimId === nextFocus.claimId &&
            item.nodeId === nextFocus.nodeId,
        );
        if (citation !== undefined) {
          const symbol = symbolForCitation(
            citationSymbolIndex,
            citation.claimId,
            citation.nodeId,
          );
          jumpToMarker(
            destination,
            content,
            markerForCitation(citation, symbol),
            false,
          );
          return;
        }
      }
      updateCodeState(destination, (current) => ({
        ...current,
        tab: "evidence",
        activeMarkerId: null,
      }));
    },
    [
      destination,
      content,
      markers,
      model,
      citationSymbolIndex,
      updateCodeState,
      jumpToMarker,
    ],
  );

  const handleSelectGutterMarker = useCallback(
    (marker: CodeMarker): void => {
      if (destination.kind === "overview") return;
      const targetKey = destinationKey(destination);
      setFocusByDestination((current) =>
        new Map(current).set(targetKey, marker.focus),
      );
      updateCodeState(destination, (current) => ({
        ...current,
        activeMarkerId: marker.id,
      }));
      setExplanationOpen(true);
      requestDrawerScroll(anchorIdForMarker(marker));
    },
    [destination, updateCodeState, requestDrawerScroll],
  );

  const handleTabChange = useCallback(
    (nextTab: WorkspaceTab): void => {
      if (destination.kind === "overview") return;
      updateCodeState(destination, (current) => {
        const nextModes = new Map(current.codeModeByFile);
        if (selectedFilePath !== null && isCodeViewTab(nextTab)) {
          nextModes.set(selectedFilePath, nextTab);
        }
        return {
          ...current,
          tab: nextTab,
          codeModeByFile: nextModes,
        };
      });
    },
    [destination, selectedFilePath, updateCodeState],
  );

  const handleCodeModeChange = useCallback(
    (nextMode: CodeViewMode): void => {
      handleTabChange(nextMode);
    },
    [handleTabChange],
  );

  const handleDiffLayoutChange = useCallback(
    (layout: DiffLayoutMode): void => {
      if (destination.kind === "overview") return;
      updateCodeState(destination, (current) => ({
        ...current,
        diffLayout: layout,
      }));
    },
    [destination, updateCodeState],
  );

  const selectFile = useCallback(
    (file: RailFile): void => {
      if (destination.kind === "overview") return;
      const targetKey = destinationKey(destination);
      setFocusByDestination((current) =>
        new Map(current).set(targetKey, { kind: "file", path: file.path }),
      );
      updateCodeState(destination, (current) => {
        const previousFile =
          content?.files.find(
            (item) => item.path === current.selectedFilePath,
          ) ?? null;
        const inheritCurrentMode =
          (previousFile === null || previousFile.changed) &&
          current.tab !== null &&
          isCodeViewTab(current.tab);
        const currentCodeMode = inheritCurrentMode ? current.tab : null;
        const nextMode = resolveCodeModeForFile(
          file,
          current.codeModeByFile,
          currentCodeMode,
        );
        const nextModes = new Map(current.codeModeByFile);
        nextModes.set(file.path, nextMode);
        const keepMarker =
          current.activeMarkerId !== null &&
          markers.some(
            (marker) =>
              marker.id === current.activeMarkerId && marker.path === file.path,
          );
        return {
          ...current,
          selectedFilePath: file.path,
          tab: nextMode,
          codeModeByFile: nextModes,
          activeMarkerId: keepMarker ? current.activeMarkerId : null,
        };
      });
    },
    [destination, content, markers, updateCodeState],
  );

  useEffect(() => {
    const workspace = workspaceRef.current;
    if (
      workspace === null ||
      workspace.getClientRects().length === 0 ||
      document.querySelector("dialog[open]") !== null
    ) {
      return;
    }
    const active = document.activeElement;
    if (
      active !== null &&
      active !== document.body &&
      workspace.contains(active)
    ) {
      return;
    }
    const heading =
      workspace.querySelector<HTMLElement>("#review-heading") ??
      contentRef.current;
    heading?.focus({ preventScroll: true });
  }, [summary.runId]);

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
      navigation.findingId !== null ||
      drawerAnchor !== null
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
  }, [explanationOpen, navigation, drawerAnchor]);

  useEffect(() => {
    if (!explanationOpen || drawerAnchor === null) return;
    const target = document.getElementById(drawerAnchor.elementId);
    if (target !== null) {
      target.scrollIntoView({ block: "nearest" });
    }
  }, [explanationOpen, drawerAnchor]);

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
        if (mobileRailOpen) {
          event.preventDefault();
          setMobileRailOpen(false);
          return;
        }
        if (
          destination.kind !== "overview" &&
          isOverlayInspector &&
          explanationOpen
        ) {
          event.preventDefault();
          setExplanationOpen(false);
          return;
        }
        if (destination.kind === "overview") return;
        event.preventDefault();
        navigate(overviewDestination);
        return;
      }
      if (
        (event.key === "j" || event.key === "k") &&
        destination.kind !== "overview" &&
        content !== null &&
        markers.length > 0
      ) {
        const currentIndex =
          activeMarkerId === null
            ? -1
            : markers.findIndex((marker) => marker.id === activeMarkerId);
        let nextIndex: number;
        if (event.key === "j") {
          nextIndex =
            currentIndex < 0
              ? 0
              : Math.min(currentIndex + 1, markers.length - 1);
        } else {
          nextIndex =
            currentIndex < 0
              ? markers.length - 1
              : Math.max(currentIndex - 1, 0);
        }
        const nextMarker = markers[nextIndex];
        if (nextMarker === undefined) return;
        event.preventDefault();
        jumpToMarker(destination, content, nextMarker, explanationOpen);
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
  }, [
    destination,
    content,
    markers,
    activeMarkerId,
    explanationOpen,
    isOverlayInspector,
    mobileRailOpen,
    railDestinations,
    navigate,
    jumpToMarker,
  ]);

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
      aria-label="Change review workspace"
      data-destination={
        destination.kind !== "overview" && content !== null
          ? "workspace"
          : "overview"
      }
    >
      {actionError === null ? null : (
        <ActionAlert error={actionError} className="action-alert review-alert">
          <button type="button" onClick={onDismissActionError}>
            Dismiss
          </button>
        </ActionAlert>
      )}
      {runFreshness === "stale" ? (
        <StaleRunBanner onRunAnalysisAgain={onRunAnalysisAgain} />
      ) : null}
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
          mobileOpen={mobileRailOpen}
          onCloseMobile={() => setMobileRailOpen(false)}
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
              key={currentDestKey}
              runId={summary.runId}
              repositoryPath={summary.repository.canonicalPath}
              destination={destination}
              content={content}
              focus={focus}
              onFocus={handleFocus}
              tab={activeTab}
              onTab={handleTabChange}
              explanationOpen={explanationOpen}
              isOverlayInspector={isOverlayInspector}
              onToggleExplanation={toggleExplanation}
              onCloseExplanation={() => setExplanationOpen(false)}
              onOpenMobileRail={() => setMobileRailOpen(true)}
              selectedFile={selectedFile}
              diffLayout={activeDiffLayout}
              onDiffLayoutChange={handleDiffLayoutChange}
              fileContent={fileContent}
              onRetryFileContent={retryFileContent}
              markers={markers}
              activeMarkerId={activeMarkerId}
              jumpRequest={jumpRequest}
              structural={model.structural}
              analyzedCommitNotCheckedOut={analyzedCommitNotCheckedOut}
              onSelectMarker={handleSelectGutterMarker}
              onCodeModeChange={handleCodeModeChange}
              onOpenTestFile={handleOpenTestFile}
            />
          ) : null}
          <div
            className="review-overview"
            hidden={destination.kind !== "overview" && content !== null}
          >
            <div className="overview-mobile-rail-bar">
              <button
                type="button"
                className="secondary-button"
                onClick={() => setMobileRailOpen(true)}
              >
                <Icon name="menu" />
                Review sections
              </button>
            </div>
            <ChangeOverview
              overview={overview}
              quoteIndex={quoteIndex}
              changedFilesError={
                changedFiles.kind === "failed" ? changedFiles.error : null
              }
              limitationStepCount={
                summary.terminal?.kind === "completedWithLimitations"
                  ? summary.terminal.limitationCount
                  : null
              }
              onOpenArea={(areaId) => navigate({ kind: "area", areaId })}
              onOpenFinding={handleOpenFinding}
              onOpenChangedFile={handleOpenChangedFile}
            />
          </div>
        </section>
      </div>
    </section>
  );
}
