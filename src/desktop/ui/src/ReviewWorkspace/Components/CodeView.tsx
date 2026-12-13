import { useEffect, useRef, useState } from "react";
import type { editor, IRange } from "monaco-editor/editor.js";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import { ActionError } from "../../Actions/Models/ActionError";
import type { AnalysisFileContent } from "../../Analysis/Models/AnalysisFileContent";
import type { AnalysisFileStatus } from "../../Analysis/Models/AnalysisFileStatus";
import type { AnalysisLineRange } from "../../Analysis/Models/AnalysisLineRange";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";
import { Icon } from "../../Visuals/Components/Icon";
import {
  maxCircledMarkerNumber,
  monacoSideBySideBreakpointPx,
  monacoUnchangedContextLines,
  monacoUnchangedMinimumLines,
  monacoUnchangedRevealLines,
} from "../Constants/monacoConstants";
import type { CodeJumpRequest } from "../Models/CodeJumpRequest";
import type { CodeMarker, CodeMarkerLineRange } from "../Models/CodeMarker";
import type { CodeViewMode } from "../Models/CodeViewMode";
import type { DiffLayoutMode } from "../Models/DiffLayoutMode";
import type { FilePairContent } from "../Models/FilePairContent";
import type { MonacoApi, MonacoRuntime } from "../Models/MonacoRuntime";
import { describeFindingSeverity } from "../Services/describeFindingSeverity";
import { copyPathLine, openInVsCode } from "../Services/editorLinksClient";
import { isRangeHiddenInKeyChanges } from "../Services/isLineHiddenInKeyChanges";
import { loadMonacoRuntime } from "../Services/loadMonacoRuntime";
import { CodeViewBanners } from "./CodeViewBanners";
import { CodeViewHeader } from "./CodeViewHeader";
import { CodeViewStatePanel } from "./CodeViewStatePanel";
import type { CodeViewStatePanelKind } from "./CodeViewStatePanel";

export interface CodeViewProps {
  readonly runId: string;
  readonly repositoryPath: string;
  readonly path: string;
  readonly previousPath: string | null;
  readonly fileStatus: AnalysisFileStatus;
  readonly isChangedFile: boolean;
  readonly isUnexplained: boolean;
  readonly mode: CodeViewMode;
  readonly diffLayout: DiffLayoutMode;
  readonly content: FilePairContent;
  readonly markers: readonly CodeMarker[];
  readonly activeMarkerId: string | null;
  readonly jumpRequest: CodeJumpRequest | null;
  readonly hasEvidenceQuotes: boolean;
  readonly analyzedCommitNotCheckedOut: boolean;
  readonly onModeChange: (mode: CodeViewMode) => void;
  readonly onDiffLayoutChange: (layout: DiffLayoutMode) => void;
  readonly onSelectMarker: (marker: CodeMarker) => void;
  readonly onRetryLoad: () => void;
  readonly onOpenEvidenceTab: () => void;
}

type MonacoLoadState =
  | { readonly kind: "loading" }
  | { readonly kind: "ready"; readonly runtime: MonacoRuntime }
  | { readonly kind: "failed" };

interface DiffLineMap {
  readonly key: string;
  readonly lineChanges: readonly editor.ILineChange[];
  readonly modifiedLineCount: number;
}

interface AttachedDiffModel {
  readonly key: string;
  readonly original: editor.ITextModel;
  readonly modified: editor.ITextModel;
}

type CodeViewScreen =
  | {
      readonly kind: "state";
      readonly panel: CodeViewStatePanelKind;
      readonly error: ActionError | null;
      readonly tooLargeSide: "before" | "after" | null;
    }
  | {
      readonly kind: "diff";
      readonly beforeText: string;
      readonly afterText: string;
    }
  | {
      readonly kind: "file";
      readonly side: ReadingSide;
      readonly text: string;
      readonly changedLines: readonly AnalysisLineRange[] | null;
    };

const readOnlyEditorOptions = {
  readOnly: true,
  domReadOnly: true,
  automaticLayout: true,
  glyphMargin: true,
  folding: true,
  minimap: { enabled: false },
  scrollBeyondLastLine: false,
  fontFamily: '"JetBrains Mono", ui-monospace, monospace',
  fontSize: 15,
  lineHeight: 23,
  renderLineHighlight: "line",
} satisfies editor.IStandaloneEditorConstructionOptions;

function hideUnchangedRegionsOptions(
  enabled: boolean,
): editor.IDiffEditorOptions["hideUnchangedRegions"] {
  return {
    enabled,
    contextLineCount: monacoUnchangedContextLines,
    minimumLineCount: monacoUnchangedMinimumLines,
    revealLineCount: monacoUnchangedRevealLines,
  };
}

function runtimeOf(loadState: MonacoLoadState): MonacoRuntime | null {
  return loadState.kind === "ready" ? loadState.runtime : null;
}

function availableText(content: AnalysisFileContent | null): string {
  return content?.state === "available" ? (content.text ?? "") : "";
}

function tooLargeSideOf(
  before: AnalysisFileContent | null,
  after: AnalysisFileContent | null,
): "before" | "after" | null {
  const beforeTooLarge = before?.state === "tooLarge";
  const afterTooLarge = after?.state === "tooLarge";
  if (beforeTooLarge === afterTooLarge) {
    return null;
  }
  return beforeTooLarge ? "before" : "after";
}

function stateScreen(
  panel: CodeViewStatePanelKind,
  error: ActionError | null = null,
  side: "before" | "after" | null = null,
): CodeViewScreen {
  return { kind: "state", panel, error, tooLargeSide: side };
}

function evaluateDiffScreen(
  before: AnalysisFileContent | null,
  after: AnalysisFileContent | null,
): CodeViewScreen {
  if (before?.state === "tooLarge" || after?.state === "tooLarge") {
    return stateScreen("tooLarge", null, tooLargeSideOf(before, after));
  }
  if (before?.state === "unavailable" || after?.state === "unavailable") {
    return stateScreen("unavailable");
  }
  const beforeAbsent = before === null || before.state === "absent";
  const afterAbsent = after === null || after.state === "absent";
  if (beforeAbsent && afterAbsent) {
    return stateScreen("absent");
  }
  const afterText = availableText(after);
  const beforeText = before === null ? afterText : availableText(before);
  return {
    kind: "diff",
    beforeText,
    afterText: after === null ? beforeText : afterText,
  };
}

function evaluateFileScreen(
  before: AnalysisFileContent | null,
  after: AnalysisFileContent | null,
  isChangedFile: boolean,
): CodeViewScreen {
  if (after?.state === "available") {
    return {
      kind: "file",
      side: "after",
      text: availableText(after),
      changedLines: after.changedLines,
    };
  }
  if (after?.state === "absent" && before?.state === "available") {
    return {
      kind: "file",
      side: "before",
      text: availableText(before),
      changedLines: before?.changedLines ?? null,
    };
  }
  if (!isChangedFile && before?.state === "available") {
    return {
      kind: "file",
      side: "before",
      text: availableText(before),
      changedLines: before?.changedLines ?? null,
    };
  }
  if (before?.state === "tooLarge" || after?.state === "tooLarge") {
    return stateScreen("tooLarge", null, tooLargeSideOf(before, after));
  }
  if (before?.state === "unavailable" || after?.state === "unavailable") {
    return stateScreen("unavailable");
  }
  return stateScreen("absent");
}

function evaluateScreen(
  content: FilePairContent,
  mode: CodeViewMode,
  isChangedFile: boolean,
): CodeViewScreen {
  if (content.kind === "loading") {
    return stateScreen("loading");
  }
  if (content.kind === "failed") {
    return stateScreen("failed", content.error);
  }
  const before = content.before;
  const after = content.after;
  if (before?.state === "withheld" || after?.state === "withheld") {
    return stateScreen("withheld");
  }
  if (before?.state === "binary" || after?.state === "binary") {
    return stateScreen("binary");
  }
  if (mode === "keyChanges" || mode === "fullDiff") {
    return evaluateDiffScreen(before, after);
  }
  return evaluateFileScreen(before, after, isChangedFile);
}

function markerFocusRanges(marker: CodeMarker): readonly CodeMarkerLineRange[] {
  return marker.focusRanges.length > 0
    ? marker.focusRanges
    : [{ startLine: marker.startLine, endLine: marker.endLine }];
}

function markerHoverMessage(marker: CodeMarker): string {
  return marker.kind === "claim"
    ? `Claim ${marker.number}: ${marker.title}`
    : `${describeFindingSeverity(marker.severity)} finding: ${marker.title}`;
}

function glyphClassName(marker: CodeMarker, isActive: boolean): string {
  const classes = ["code-marker-glyph"];
  if (marker.kind === "claim") {
    classes.push("code-marker-claim");
    classes.push(
      marker.number >= 1 && marker.number <= maxCircledMarkerNumber
        ? `code-marker-n-${marker.number}`
        : "code-marker-n-many",
    );
  } else {
    classes.push("code-marker-finding");
    classes.push(`code-marker-finding-${marker.severity}`);
  }
  if (isActive) {
    classes.push("code-marker-active");
  }
  return classes.join(" ");
}

function focusLineClassName(marker: CodeMarker, isActive: boolean): string {
  const classes = ["code-marker-focus-line"];
  if (marker.kind === "finding") {
    classes.push(`code-marker-focus-line-${marker.severity}`);
  }
  if (isActive) {
    classes.push("code-marker-focus-line-active");
  }
  return classes.join(" ");
}

function buildMarkerDecorations(
  monaco: MonacoApi,
  markers: readonly CodeMarker[],
  path: string,
  side: ReadingSide,
  activeMarkerId: string | null,
): editor.IModelDeltaDecoration[] {
  const decorations: editor.IModelDeltaDecoration[] = [];
  for (const marker of markers) {
    if (marker.path !== path || marker.side !== side) {
      continue;
    }
    const isActive = marker.id === activeMarkerId;
    const lane =
      marker.kind === "finding"
        ? monaco.editor.GlyphMarginLane.Right
        : monaco.editor.GlyphMarginLane.Left;
    for (const focusRange of markerFocusRanges(marker)) {
      decorations.push({
        range: {
          startLineNumber: focusRange.startLine,
          endLineNumber: focusRange.startLine,
          startColumn: 1,
          endColumn: 1,
        },
        options: {
          glyphMarginClassName: glyphClassName(marker, isActive),
          glyphMargin: { position: lane },
          glyphMarginHoverMessage: { value: markerHoverMessage(marker) },
        },
      });
      decorations.push({
        range: {
          startLineNumber: focusRange.startLine,
          endLineNumber: focusRange.endLine,
          startColumn: 1,
          endColumn: 1,
        },
        options: {
          isWholeLine: true,
          className: focusLineClassName(marker, isActive),
        },
      });
    }
  }
  return decorations;
}

function buildFileDecorations(
  monaco: MonacoApi,
  markers: readonly CodeMarker[],
  path: string,
  side: ReadingSide,
  activeMarkerId: string | null,
  changedLines: readonly AnalysisLineRange[] | null,
): editor.IModelDeltaDecoration[] {
  const decorations = buildMarkerDecorations(
    monaco,
    markers,
    path,
    side,
    activeMarkerId,
  );
  if (side !== "after" || changedLines === null) {
    return decorations;
  }
  for (const changedLine of changedLines) {
    decorations.push({
      range: {
        startLineNumber: changedLine.startLine,
        endLineNumber: changedLine.endLine,
        startColumn: 1,
        endColumn: 1,
      },
      options: { linesDecorationsClassName: "code-changed-line-bar" },
    });
  }
  return decorations;
}

function findMarkerAtLine(
  markers: readonly CodeMarker[],
  path: string,
  side: ReadingSide,
  lineNumber: number,
  preferredKind: CodeMarker["kind"] | null,
): CodeMarker | null {
  const allCandidates = markers.filter(
    (marker) => marker.path === path && marker.side === side,
  );
  const ordered =
    preferredKind === null
      ? allCandidates
      : [
          ...allCandidates.filter((marker) => marker.kind === preferredKind),
          ...allCandidates.filter((marker) => marker.kind !== preferredKind),
        ];
  const byFocusStart = ordered.find((marker) =>
    markerFocusRanges(marker).some(
      (focusRange) => focusRange.startLine === lineNumber,
    ),
  );
  if (byFocusStart !== undefined) {
    return byFocusStart;
  }
  const withinFocus = ordered.find((marker) =>
    markerFocusRanges(marker).some(
      (focusRange) =>
        lineNumber >= focusRange.startLine && lineNumber <= focusRange.endLine,
    ),
  );
  if (withinFocus !== undefined) {
    return withinFocus;
  }
  return (
    ordered.find(
      (marker) =>
        lineNumber >= marker.startLine && lineNumber <= marker.endLine,
    ) ?? null
  );
}

function handleGutterMouseDown(
  monaco: MonacoApi,
  event: editor.IEditorMouseEvent,
  side: ReadingSide,
  markers: readonly CodeMarker[],
  path: string,
  onSelectMarker: (marker: CodeMarker) => void,
): void {
  if (event.target.type !== monaco.editor.MouseTargetType.GUTTER_GLYPH_MARGIN) {
    return;
  }
  const lineNumber = event.target.position?.lineNumber;
  if (lineNumber === undefined) {
    return;
  }
  const clickedLane = event.target.detail.glyphMarginLane;
  const preferredKind: CodeMarker["kind"] | null =
    clickedLane === monaco.editor.GlyphMarginLane.Right
      ? "finding"
      : clickedLane === monaco.editor.GlyphMarginLane.Left
        ? "claim"
        : null;
  const marker = findMarkerAtLine(
    markers,
    path,
    side,
    lineNumber,
    preferredKind,
  );
  if (marker !== null) {
    onSelectMarker(marker);
  }
}

function mapOriginalLineToModified(
  lineChanges: readonly editor.ILineChange[],
  originalLine: number,
  modifiedLineCount: number,
): number {
  const maxLine = Math.max(modifiedLineCount, 1);
  let offset = 0;
  for (const change of lineChanges) {
    const origStart = change.originalStartLineNumber;
    const isPureInsertion = change.originalEndLineNumber === 0;
    const origEnd = isPureInsertion ? origStart : change.originalEndLineNumber;
    const modStart = change.modifiedStartLineNumber;
    const isPureDeletion = change.modifiedEndLineNumber === 0;
    const modEnd = isPureDeletion ? modStart : change.modifiedEndLineNumber;
    if (isPureInsertion) {
      if (originalLine <= origStart) {
        break;
      }
      offset += isPureDeletion ? 0 : modEnd - modStart + 1;
      continue;
    }
    if (originalLine < origStart) {
      break;
    }
    if (originalLine <= origEnd) {
      return Math.min(Math.max(modStart, 1), maxLine);
    }
    const origDelta = origEnd - origStart + 1;
    const modDelta = isPureDeletion ? 0 : modEnd - modStart + 1;
    offset += modDelta - origDelta;
  }
  return Math.min(Math.max(originalLine + offset, 1), maxLine);
}

function jumpTargetRange(marker: CodeMarker): CodeMarkerLineRange {
  if (marker.symbolStartLine !== null) {
    return {
      startLine: marker.symbolStartLine,
      endLine: marker.symbolStartLine,
    };
  }
  return (
    marker.focusRanges[0] ?? {
      startLine: marker.startLine,
      endLine: marker.endLine,
    }
  );
}

function clampRange(range: CodeMarkerLineRange, totalLines: number): IRange {
  const maxLine = Math.max(1, totalLines);
  const startLine = Math.min(Math.max(range.startLine, 1), maxLine);
  const endLine = Math.min(Math.max(range.endLine, startLine), maxLine);
  return {
    startLineNumber: startLine,
    endLineNumber: endLine,
    startColumn: 1,
    endColumn: 1,
  };
}

export function CodeView({
  runId,
  repositoryPath,
  path,
  previousPath,
  fileStatus,
  isChangedFile,
  isUnexplained,
  mode,
  diffLayout,
  content,
  markers,
  activeMarkerId,
  jumpRequest,
  hasEvidenceQuotes,
  analyzedCommitNotCheckedOut,
  onModeChange,
  onDiffLayoutChange,
  onSelectMarker,
  onRetryLoad,
  onOpenEvidenceTab,
}: CodeViewProps) {
  const [loadState, setLoadState] = useState<MonacoLoadState>({
    kind: "loading",
  });
  const [retryToken, setRetryToken] = useState(0);
  const [isNarrowDiffHost, setIsNarrowDiffHost] = useState(false);
  const [diffLineMap, setDiffLineMap] = useState<DiffLineMap | null>(null);

  const activeMarker =
    activeMarkerId === null
      ? null
      : (markers.find(
          (marker) => marker.id === activeMarkerId && marker.path === path,
        ) ?? null);
  const requestedMarker =
    jumpRequest !== null &&
    jumpRequest.marker.path === path &&
    jumpRequest.marker.id === activeMarkerId
      ? jumpRequest.marker
      : null;
  const focusMarker = activeMarker ?? requestedMarker;
  const rawMarkerLine = Math.max(
    1,
    focusMarker !== null
      ? (focusMarker.symbolStartLine ??
          focusMarker.focusRanges[0]?.startLine ??
          focusMarker.startLine)
      : 1,
  );
  const symbolLabel = focusMarker?.symbolLabel ?? null;
  const isAfterSideAbsent =
    fileStatus === "deleted" ||
    (content.kind === "loaded" && content.after?.state === "absent");
  const needsBeforeMapping =
    focusMarker !== null &&
    focusMarker.side === "before" &&
    isChangedFile &&
    fileStatus !== "unchanged" &&
    !isAfterSideAbsent;
  const pairDiffKey =
    content.kind === "loaded" &&
    content.before?.state === "available" &&
    content.after?.state === "available"
      ? `${runId}\0${path}\0${(content.before.text ?? "").length}\0${(content.after.text ?? "").length}`
      : null;
  const activeDiffLineMap =
    pairDiffKey !== null && diffLineMap?.key === pairDiffKey
      ? diffLineMap
      : null;
  const beforeSourceLine = needsBeforeMapping ? rawMarkerLine : null;
  const beforeLineMapped = needsBeforeMapping && activeDiffLineMap !== null;
  const selectedLine = needsBeforeMapping
    ? activeDiffLineMap !== null
      ? mapOriginalLineToModified(
          activeDiffLineMap.lineChanges,
          rawMarkerLine,
          activeDiffLineMap.modifiedLineCount,
        )
      : 1
    : rawMarkerLine;
  const linkKey = `${path}\0${selectedLine}`;

  type EditorLinkError =
    | { readonly kind: "action"; readonly error: ActionError }
    | {
        readonly kind: "message";
        readonly title: string;
        readonly message: string;
      };

  const [copyFeedback, setCopyFeedback] = useState<{
    readonly key: string;
    readonly status: "copied" | "failed";
  } | null>(null);
  const [openingLinkKey, setOpeningLinkKey] = useState<string | null>(null);
  const [editorErrorState, setEditorErrorState] = useState<{
    readonly key: string;
    readonly error: EditorLinkError;
  } | null>(null);
  const copyTimerRef = useRef<number | null>(null);
  const isMountedRef = useRef(true);

  const copyState: "idle" | "copied" | "failed" =
    copyFeedback?.key === linkKey ? copyFeedback.status : "idle";
  const openingVsCode = openingLinkKey === linkKey;
  const editorError: EditorLinkError | null =
    editorErrorState?.key === linkKey ? editorErrorState.error : null;

  useEffect(() => {
    isMountedRef.current = true;
    return () => {
      isMountedRef.current = false;
      if (copyTimerRef.current !== null) {
        window.clearTimeout(copyTimerRef.current);
        copyTimerRef.current = null;
      }
    };
  }, []);

  const runtime = runtimeOf(loadState);
  const screen = evaluateScreen(content, mode, isChangedFile);
  const screenKind = screen.kind;
  const diffScreen = screen.kind === "diff" ? screen : null;
  const fileScreen = screen.kind === "file" ? screen : null;
  const diffBeforeText = diffScreen?.beforeText ?? null;
  const diffAfterText = diffScreen?.afterText ?? null;
  const fileSide = fileScreen?.side ?? null;
  const fileText = fileScreen?.text ?? null;
  const fileChangedLines = fileScreen?.changedLines ?? null;

  const editorHostRef = useRef<HTMLDivElement>(null);
  const hostRef = useRef<HTMLDivElement>(null);
  const diffEditorRef = useRef<editor.IStandaloneDiffEditor | null>(null);
  const fileEditorRef = useRef<editor.IStandaloneCodeEditor | null>(null);
  const originalDecorationsRef =
    useRef<editor.IEditorDecorationsCollection | null>(null);
  const modifiedDecorationsRef =
    useRef<editor.IEditorDecorationsCollection | null>(null);
  const fileDecorationsRef = useRef<editor.IEditorDecorationsCollection | null>(
    null,
  );
  const markersRef = useRef(markers);
  const pathRef = useRef(path);
  const modeRef = useRef(mode);
  const diffLayoutRef = useRef(diffLayout);
  const fileSideRef = useRef<ReadingSide>("after");
  const onSelectMarkerRef = useRef(onSelectMarker);
  const onModeChangeRef = useRef(onModeChange);
  const handledJumpSequenceRef = useRef<number | null>(null);
  const pendingJumpSequenceRef = useRef<number | null>(null);
  const currentDiffModelRef = useRef<AttachedDiffModel | null>(null);
  const diffReadyModelKeyRef = useRef<string | null>(null);

  useEffect(() => {
    markersRef.current = markers;
    pathRef.current = path;
    modeRef.current = mode;
    diffLayoutRef.current = diffLayout;
    if (fileSide !== null) {
      fileSideRef.current = fileSide;
    }
    onSelectMarkerRef.current = onSelectMarker;
    onModeChangeRef.current = onModeChange;
  });

  useEffect(() => {
    const element = editorHostRef.current;
    if (element === null) {
      return undefined;
    }
    const updateNarrow = (width: number) => {
      if (width > 0) {
        setIsNarrowDiffHost(width <= monacoSideBySideBreakpointPx);
      }
    };
    updateNarrow(element.getBoundingClientRect().width);
    const observer = new ResizeObserver((entries) => {
      const entry = entries[0];
      if (entry !== undefined) {
        updateNarrow(entry.contentRect.width);
      }
    });
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, []);

  useEffect(() => {
    let isActive = true;
    loadMonacoRuntime()
      .then((loadedRuntime) => {
        if (isActive) {
          setLoadState({ kind: "ready", runtime: loadedRuntime });
        }
      })
      .catch(() => {
        if (isActive) {
          setLoadState({ kind: "failed" });
        }
      });
    return () => {
      isActive = false;
    };
  }, [retryToken]);

  useEffect(() => {
    if (runtime === null || screenKind === "state") {
      return undefined;
    }
    const host = hostRef.current;
    if (host === null) {
      return undefined;
    }
    const monaco = runtime.monaco;

    if (screenKind === "diff") {
      const diffEditor = monaco.editor.createDiffEditor(host, {
        ...readOnlyEditorOptions,
        renderSideBySide: diffLayoutRef.current === "sideBySide",
        renderSideBySideInlineBreakpoint: monacoSideBySideBreakpointPx,
        hideUnchangedRegions: hideUnchangedRegionsOptions(
          modeRef.current === "keyChanges",
        ),
      });
      diffEditorRef.current = diffEditor;
      currentDiffModelRef.current = null;
      diffReadyModelKeyRef.current = null;
      const diffReadyDisposable = diffEditor.onDidUpdateDiff(() => {
        const attached = currentDiffModelRef.current;
        const model = diffEditor.getModel();
        if (
          attached === null ||
          model === null ||
          model.original !== attached.original ||
          model.modified !== attached.modified
        ) {
          return;
        }
        diffReadyModelKeyRef.current = attached.key;
        const lineChanges = diffEditor.getLineChanges();
        if (lineChanges !== null) {
          setDiffLineMap({
            key: attached.key,
            lineChanges,
            modifiedLineCount: model.modified.getLineCount(),
          });
        }
      });
      const mouseDownDisposables = [
        diffReadyDisposable,
        diffEditor
          .getOriginalEditor()
          .onMouseDown((event) =>
            handleGutterMouseDown(
              monaco,
              event,
              "before",
              markersRef.current,
              pathRef.current,
              onSelectMarkerRef.current,
            ),
          ),
        diffEditor
          .getModifiedEditor()
          .onMouseDown((event) =>
            handleGutterMouseDown(
              monaco,
              event,
              "after",
              markersRef.current,
              pathRef.current,
              onSelectMarkerRef.current,
            ),
          ),
      ];
      return () => {
        for (const disposable of mouseDownDisposables) {
          disposable.dispose();
        }
        diffEditor.setModel(null);
        diffEditor.dispose();
        diffEditorRef.current = null;
        currentDiffModelRef.current = null;
        diffReadyModelKeyRef.current = null;
        originalDecorationsRef.current = null;
        modifiedDecorationsRef.current = null;
      };
    }

    const fileEditor = monaco.editor.create(host, readOnlyEditorOptions);
    fileEditorRef.current = fileEditor;
    const mouseDownDisposable = fileEditor.onMouseDown((event) =>
      handleGutterMouseDown(
        monaco,
        event,
        fileSideRef.current,
        markersRef.current,
        pathRef.current,
        onSelectMarkerRef.current,
      ),
    );
    return () => {
      mouseDownDisposable.dispose();
      fileEditor.setModel(null);
      fileEditor.dispose();
      fileEditorRef.current = null;
      fileDecorationsRef.current = null;
    };
  }, [runtime, screenKind]);

  useEffect(() => {
    const diffEditor = diffEditorRef.current;
    if (runtime === null || screenKind !== "diff" || diffEditor === null) {
      return;
    }
    diffEditor.updateOptions({
      renderSideBySide: diffLayout === "sideBySide",
      renderSideBySideInlineBreakpoint: monacoSideBySideBreakpointPx,
      hideUnchangedRegions: hideUnchangedRegionsOptions(mode === "keyChanges"),
    });
  }, [runtime, screenKind, mode, diffLayout]);

  useEffect(() => {
    if (runtime === null) {
      return;
    }
    if (screenKind === "diff" && diffBeforeText !== null) {
      const diffEditor = diffEditorRef.current;
      if (diffEditor === null || diffAfterText === null) {
        return;
      }
      const nextModelKey = `${runId}\0${path}\0${diffBeforeText.length}\0${diffAfterText.length}`;
      const original = runtime.getOrCreateModel(
        runId,
        "before",
        path,
        diffBeforeText,
      );
      const modified = runtime.getOrCreateModel(
        runId,
        "after",
        path,
        diffAfterText,
      );
      const currentModel = diffEditor.getModel();
      if (
        currentModel?.original !== original ||
        currentModel?.modified !== modified ||
        currentDiffModelRef.current?.key !== nextModelKey
      ) {
        currentDiffModelRef.current = {
          key: nextModelKey,
          original,
          modified,
        };
        diffReadyModelKeyRef.current = null;
        diffEditor.setModel({ original, modified });
      }
      return;
    }
    if (screenKind === "file" && fileSide !== null && fileText !== null) {
      const fileEditor = fileEditorRef.current;
      if (fileEditor === null) {
        return;
      }
      const model = runtime.getOrCreateModel(runId, fileSide, path, fileText);
      fileEditor.setModel(model);
    }
  }, [
    runtime,
    screenKind,
    runId,
    path,
    diffBeforeText,
    diffAfterText,
    fileSide,
    fileText,
  ]);

  useEffect(() => {
    if (runtime === null) {
      return;
    }
    if (screenKind === "diff") {
      const diffEditor = diffEditorRef.current;
      if (diffEditor === null) {
        return;
      }
      const originalDecorations =
        originalDecorationsRef.current ??
        diffEditor.getOriginalEditor().createDecorationsCollection();
      const modifiedDecorations =
        modifiedDecorationsRef.current ??
        diffEditor.getModifiedEditor().createDecorationsCollection();
      originalDecorationsRef.current = originalDecorations;
      modifiedDecorationsRef.current = modifiedDecorations;
      originalDecorations.set(
        buildMarkerDecorations(
          runtime.monaco,
          markers,
          path,
          "before",
          activeMarkerId,
        ),
      );
      modifiedDecorations.set(
        buildMarkerDecorations(
          runtime.monaco,
          markers,
          path,
          "after",
          activeMarkerId,
        ),
      );
      return;
    }
    if (screenKind === "file" && fileSide !== null) {
      const fileEditor = fileEditorRef.current;
      if (fileEditor === null) {
        return;
      }
      const fileDecorations =
        fileDecorationsRef.current ?? fileEditor.createDecorationsCollection();
      fileDecorationsRef.current = fileDecorations;
      fileDecorations.set(
        buildFileDecorations(
          runtime.monaco,
          markers,
          path,
          fileSide,
          activeMarkerId,
          fileChangedLines,
        ),
      );
    }
  }, [
    runtime,
    screenKind,
    markers,
    path,
    activeMarkerId,
    fileSide,
    fileChangedLines,
  ]);

  useEffect(() => {
    const request = jumpRequest;
    if (
      runtime === null ||
      request === null ||
      request.marker.path !== path ||
      handledJumpSequenceRef.current === request.sequence ||
      pendingJumpSequenceRef.current === request.sequence
    ) {
      return undefined;
    }
    const sequence = request.sequence;
    const marker = request.marker;
    const targetRange = jumpTargetRange(marker);

    if (screenKind === "file") {
      const fileEditor = fileEditorRef.current;
      const model = fileEditor?.getModel() ?? null;
      if (fileEditor === null || model === null) {
        return undefined;
      }
      fileEditor.revealRangeInCenter(
        clampRange(targetRange, model.getLineCount()),
      );
      handledJumpSequenceRef.current = sequence;
      return undefined;
    }

    if (screenKind !== "diff") {
      return undefined;
    }
    const diffEditor = diffEditorRef.current;
    const diffModel = diffEditor?.getModel() ?? null;
    if (diffEditor === null || diffModel === null) {
      return undefined;
    }
    const sideModel =
      marker.side === "before" ? diffModel.original : diffModel.modified;
    const targetEditor =
      marker.side === "before"
        ? diffEditor.getOriginalEditor()
        : diffEditor.getModifiedEditor();
    const totalLines = sideModel.getLineCount();
    const clampedRange = clampRange(targetRange, totalLines);

    const revealTarget = () => {
      const originalVisible =
        diffEditor.getOriginalEditor().getLayoutInfo().width > 0;
      if (marker.side === "before" && !originalVisible) {
        const mappedLine = mapOriginalLineToModified(
          diffEditor.getLineChanges() ?? [],
          clampedRange.startLineNumber,
          diffModel.modified.getLineCount(),
        );
        diffEditor.getModifiedEditor().revealRangeInCenter({
          startLineNumber: mappedLine,
          endLineNumber: mappedLine,
          startColumn: 1,
          endColumn: 1,
        });
      } else {
        targetEditor.revealRangeInCenter(clampedRange);
      }
      handledJumpSequenceRef.current = sequence;
      pendingJumpSequenceRef.current = null;
    };

    const revealOrEscalate = () => {
      const lineChanges = diffEditor.getLineChanges();
      if (lineChanges === null) {
        return;
      }
      const hidden = isRangeHiddenInKeyChanges(
        lineChanges,
        marker.side,
        targetRange.startLine,
        targetRange.endLine,
        totalLines,
        monacoUnchangedContextLines,
        monacoUnchangedMinimumLines,
      );
      if (hidden) {
        pendingJumpSequenceRef.current = null;
        onModeChangeRef.current("fullDiff");
      } else {
        revealTarget();
      }
    };

    if (mode !== "keyChanges") {
      revealTarget();
      return undefined;
    }

    if (
      diffReadyModelKeyRef.current !== null &&
      diffReadyModelKeyRef.current === currentDiffModelRef.current?.key &&
      diffEditor.getLineChanges() !== null
    ) {
      revealOrEscalate();
      return undefined;
    }

    pendingJumpSequenceRef.current = sequence;
    const listener = diffEditor.onDidUpdateDiff(() => {
      listener.dispose();
      revealOrEscalate();
    });
    return () => {
      listener.dispose();
      pendingJumpSequenceRef.current = null;
    };
  }, [
    jumpRequest,
    path,
    mode,
    screenKind,
    runtime,
    diffBeforeText,
    diffAfterText,
    fileSide,
    fileText,
  ]);

  const deletedInFullFile =
    mode === "fullFile" &&
    content.kind === "loaded" &&
    content.after?.state === "absent" &&
    content.before?.state === "available";

  const totalRedacted =
    content.kind === "loaded"
      ? (content.before?.redactedLineCount ?? 0) +
        (content.after?.redactedLineCount ?? 0)
      : 0;

  const inlineFallback =
    screenKind === "diff" && diffLayout === "sideBySide" && isNarrowDiffHost;

  function dismissEditorError(): void {
    setEditorErrorState(null);
  }

  async function handleCopyPathLine(): Promise<void> {
    const requestLinkKey = linkKey;
    if (copyTimerRef.current !== null) {
      window.clearTimeout(copyTimerRef.current);
      copyTimerRef.current = null;
    }
    setEditorErrorState((current) =>
      current?.key === requestLinkKey ? null : current,
    );
    try {
      await copyPathLine(path, selectedLine);
      if (!isMountedRef.current) return;
      setCopyFeedback({ key: requestLinkKey, status: "copied" });
      copyTimerRef.current = window.setTimeout(() => {
        copyTimerRef.current = null;
        setCopyFeedback((current) =>
          current?.key === requestLinkKey ? null : current,
        );
      }, 2000);
    } catch (error: unknown) {
      if (!isMountedRef.current) return;
      setCopyFeedback({ key: requestLinkKey, status: "failed" });
      setEditorErrorState({
        key: requestLinkKey,
        error: {
          kind: "message",
          title: "Could not copy path:line",
          message:
            error instanceof Error && error.message.trim().length > 0
              ? error.message
              : "Could not copy path:line to the clipboard.",
        },
      });
    }
  }

  async function handleOpenInVsCode(): Promise<void> {
    if (isAfterSideAbsent || openingVsCode || analyzedCommitNotCheckedOut) {
      return;
    }
    const requestLinkKey = linkKey;
    setOpeningLinkKey(requestLinkKey);
    setEditorErrorState((current) =>
      current?.key === requestLinkKey ? null : current,
    );
    try {
      await openInVsCode(repositoryPath, path, selectedLine);
    } catch (error: unknown) {
      if (!isMountedRef.current) return;
      setEditorErrorState({
        key: requestLinkKey,
        error:
          error instanceof ActionError
            ? { kind: "action", error }
            : {
                kind: "message",
                title: "Could not open in VS Code",
                message:
                  error instanceof Error && error.message.trim().length > 0
                    ? error.message
                    : "Could not open the file in VS Code.",
              },
      });
    } finally {
      if (isMountedRef.current) {
        setOpeningLinkKey((current) =>
          current === requestLinkKey ? null : current,
        );
      }
    }
  }

  return (
    <section className="code-view" aria-label="Code view">
      <CodeViewHeader
        path={path}
        previousPath={previousPath}
        selectedLine={selectedLine}
        symbolLabel={symbolLabel}
        beforeSourceLine={beforeSourceLine}
        beforeLineMapped={beforeLineMapped}
        isChangedFile={isChangedFile}
        deletedFile={deletedInFullFile}
        afterSideAbsent={isAfterSideAbsent}
        analyzedCommitNotCheckedOut={analyzedCommitNotCheckedOut}
        mode={mode}
        diffLayout={diffLayout}
        inlineFallback={inlineFallback}
        copyState={copyState}
        openingVsCode={openingVsCode}
        onCopyPathLine={() => {
          void handleCopyPathLine();
        }}
        onOpenInVsCode={() => {
          void handleOpenInVsCode();
        }}
        onDiffLayoutChange={onDiffLayoutChange}
      />
      {editorError === null ? null : editorError.kind === "message" ? (
        <section className="action-alert code-view-editor-error" role="alert">
          <Icon name="warning" />
          <div>
            <strong>{editorError.title}</strong>
            <p className="code-view-editor-error-message">
              {editorError.message}
            </p>
            <div className="alert-actions">
              <button type="button" onClick={dismissEditorError}>
                Dismiss
              </button>
            </div>
          </div>
        </section>
      ) : (
        <ActionAlert
          error={editorError.error}
          className="action-alert code-view-editor-error"
        >
          <button type="button" onClick={dismissEditorError}>
            Dismiss
          </button>
        </ActionAlert>
      )}
      {content.kind === "loaded" && screenKind !== "state" ? (
        <CodeViewBanners
          before={content.before}
          after={content.after}
          isChangedFile={isChangedFile}
          isUnexplained={isUnexplained}
          totalRedacted={totalRedacted}
        />
      ) : null}
      <div className="code-view-editor-host" ref={editorHostRef}>
        {loadState.kind === "failed" ? (
          <section className="action-alert code-view-monaco-error" role="alert">
            <Icon name="warning" />
            <div>
              <strong>Code view failed to load.</strong>
              <p>The Monaco editor bundle could not be loaded.</p>
              <div className="alert-actions">
                <button
                  type="button"
                  onClick={() => setRetryToken((token) => token + 1)}
                >
                  Retry
                </button>
              </div>
            </div>
          </section>
        ) : screenKind === "state" ? (
          <CodeViewStatePanel
            state={screen.panel}
            error={screen.error}
            tooLargeSide={screen.tooLargeSide}
            hasEvidenceQuotes={hasEvidenceQuotes}
            onRetryLoad={onRetryLoad}
            onOpenEvidenceTab={onOpenEvidenceTab}
          />
        ) : loadState.kind === "loading" ? (
          <CodeViewStatePanel
            state="loading"
            error={null}
            tooLargeSide={null}
            hasEvidenceQuotes={false}
            onRetryLoad={onRetryLoad}
            onOpenEvidenceTab={onOpenEvidenceTab}
          />
        ) : (
          <div className="code-view-editor-surface" ref={hostRef} />
        )}
      </div>
    </section>
  );
}
