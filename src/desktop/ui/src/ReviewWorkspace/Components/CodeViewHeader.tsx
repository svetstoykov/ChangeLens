import { useId } from "react";
import { Icon } from "../../Visuals/Components/Icon";
import {
  openInVsCodeDeletedTooltip,
  openInVsCodeNotCheckedOutTooltip,
  openInVsCodeWorkingCopyNote,
} from "../Constants/editorLinkConstants";
import { monacoSideBySideBreakpointPx } from "../Constants/monacoConstants";
import type { CodeViewMode } from "../Models/CodeViewMode";
import type { DiffLayoutMode } from "../Models/DiffLayoutMode";

export interface CodeViewHeaderProps {
  readonly path: string;
  readonly previousPath: string | null;
  readonly selectedLine: number;
  readonly symbolLabel: string | null;
  readonly beforeSourceLine: number | null;
  readonly beforeLineMapped: boolean;
  readonly isChangedFile: boolean;
  readonly deletedFile: boolean;
  readonly afterSideAbsent: boolean;
  readonly analyzedCommitNotCheckedOut: boolean;
  readonly mode: CodeViewMode;
  readonly diffLayout: DiffLayoutMode;
  readonly inlineFallback: boolean;
  readonly copyState: "idle" | "copied" | "failed";
  readonly openingVsCode: boolean;
  readonly onCopyPathLine: () => void;
  readonly onOpenInVsCode: () => void;
  readonly onDiffLayoutChange: (layout: DiffLayoutMode) => void;
}

export function CodeViewHeader({
  path,
  previousPath,
  selectedLine,
  symbolLabel,
  beforeSourceLine,
  beforeLineMapped,
  isChangedFile,
  deletedFile,
  afterSideAbsent,
  analyzedCommitNotCheckedOut,
  mode,
  diffLayout,
  inlineFallback,
  copyState,
  openingVsCode,
  onCopyPathLine,
  onOpenInVsCode,
  onDiffLayoutChange,
}: CodeViewHeaderProps) {
  const vsCodeNoteId = useId();
  const isDiffMode = mode === "keyChanges" || mode === "fullDiff";
  const renamed =
    previousPath !== null && previousPath !== "" && previousPath !== path;
  const vsCodeNote = analyzedCommitNotCheckedOut
    ? openInVsCodeNotCheckedOutTooltip
    : afterSideAbsent
      ? openInVsCodeDeletedTooltip
      : openInVsCodeWorkingCopyNote;
  const effectiveDiffLayout: DiffLayoutMode = inlineFallback
    ? "inline"
    : diffLayout;

  return (
    <header className="code-view-header">
      <div className="code-view-header-left">
        <p
          className="code-view-path tabular-nums"
          title={`${path}:${selectedLine}`}
        >
          {renamed ? (
            <>
              <span className="code-view-previous-path">{previousPath}</span>
              <span className="code-view-path-arrow" aria-hidden="true">
                →
              </span>
            </>
          ) : null}
          <span className="code-view-path-with-line">
            <span className="code-view-current-path">{path}</span>
            <span className="code-view-line-indicator">:{selectedLine}</span>
          </span>
          {beforeSourceLine !== null ? (
            <span
              className="code-view-before-source"
              title={
                beforeLineMapped
                  ? `Mapped to after-change line ${selectedLine} from before-change citation line ${beforeSourceLine}.`
                  : `Defaulted to line ${selectedLine} because the citation is on before-change line ${beforeSourceLine}.`
              }
            >
              (before:{beforeSourceLine})
            </span>
          ) : null}
        </p>

        <div className="code-view-badges">
          {symbolLabel === null ? null : (
            <span
              className="code-view-symbol"
              title={`Enclosing symbol: ${symbolLabel}`}
            >
              <code>{symbolLabel}</code>
            </span>
          )}
          {renamed ? (
            <span className="code-view-badge" data-kind="renamed">
              Renamed
            </span>
          ) : null}
          {isChangedFile ? null : (
            <span className="code-view-badge" data-kind="unchanged">
              Unchanged
            </span>
          )}
          {deletedFile ? (
            <span
              className="code-view-badge"
              data-kind="deleted"
              title="Deleted — showing before-change text"
            >
              Deleted
            </span>
          ) : null}
        </div>
      </div>

      <div className="code-view-header-actions">
        <div
          className="code-view-editor-links"
          role="group"
          aria-label="Editor links"
        >
          <button
            type="button"
            className="code-view-editor-link"
            data-copy-state={copyState}
            title={`Copy ${path}:${selectedLine}`}
            onClick={onCopyPathLine}
          >
            <Icon name={copyState === "copied" ? "check" : "copy"} />
            <span>{copyState === "copied" ? "Copied" : "Copy path:line"}</span>
          </button>
          <button
            type="button"
            className="code-view-editor-link"
            disabled={
              afterSideAbsent || openingVsCode || analyzedCommitNotCheckedOut
            }
            title={vsCodeNote}
            aria-describedby={vsCodeNoteId}
            onClick={onOpenInVsCode}
          >
            <Icon name="externalLink" />
            <span>Open in VS Code</span>
          </button>
          <span className="code-view-sr-status" id={vsCodeNoteId}>
            {vsCodeNote}
          </span>
          <span className="code-view-sr-status" aria-live="polite">
            {copyState === "copied"
              ? `Copied ${path}:${selectedLine} to clipboard.`
              : ""}
          </span>
        </div>

        {isDiffMode ? (
          <div className="code-view-layout-area">
            {inlineFallback ? (
              <span
                className="code-view-inline-note tabular-nums"
                title={`Side-by-side resumes when the code pane is wider than ${monacoSideBySideBreakpointPx} px (hide inspector or widen the window).`}
              >
                Inline below {monacoSideBySideBreakpointPx} px
              </span>
            ) : null}
            <div
              className="code-view-layout-toggle"
              role="group"
              aria-label="Diff layout"
            >
              <button
                type="button"
                aria-pressed={effectiveDiffLayout === "sideBySide"}
                disabled={inlineFallback}
                title={
                  inlineFallback
                    ? `Side-by-side requires at least ${monacoSideBySideBreakpointPx} px of editor width`
                    : "Side-by-side diff"
                }
                onClick={() => onDiffLayoutChange("sideBySide")}
              >
                Side-by-side
              </button>
              <button
                type="button"
                aria-pressed={effectiveDiffLayout === "inline"}
                onClick={() => onDiffLayoutChange("inline")}
              >
                Inline
              </button>
            </div>
          </div>
        ) : null}
      </div>
    </header>
  );
}
