import { useId } from "react";
import { Icon } from "../../Visuals/Components/Icon";
import {
  openInVsCodeDeletedTooltip,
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
  const vsCodeNote = afterSideAbsent
    ? openInVsCodeDeletedTooltip
    : openInVsCodeWorkingCopyNote;

  return (
    <header className="code-view-header">
      <div className="code-view-header-row">
        <p className="code-view-path">
          {renamed ? (
            <>
              <span className="code-view-previous-path">{previousPath}</span>
              <span className="code-view-path-arrow" aria-hidden="true">
                →
              </span>
              <span className="code-view-current-path">{path}</span>
            </>
          ) : (
            <span className="code-view-current-path">{path}</span>
          )}
          <span className="code-view-line-indicator">:{selectedLine}</span>
          {beforeSourceLine !== null ? (
            <span
              className="code-view-before-source"
              title={
                beforeLineMapped
                  ? `Mapped to after-change line ${selectedLine} from before-change citation line ${beforeSourceLine}.`
                  : `Defaulted to line ${selectedLine} because the citation is on before-change line ${beforeSourceLine}.`
              }
            >
              (before :{beforeSourceLine})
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
          {isChangedFile ? null : (
            <span className="code-view-badge" data-kind="unchanged">
              Unchanged context file
            </span>
          )}
          {deletedFile ? (
            <span className="code-view-badge" data-kind="deleted">
              Deleted — showing before-change text
            </span>
          ) : null}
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
              <span>
                {copyState === "copied" ? "Copied" : "Copy path:line"}
              </span>
            </button>
            <button
              type="button"
              className="code-view-editor-link"
              disabled={afterSideAbsent || openingVsCode}
              title={vsCodeNote}
              aria-describedby={vsCodeNoteId}
              onClick={onOpenInVsCode}
            >
              <Icon name="externalLink" />
              <span>Open in VS Code</span>
            </button>
            <span className="code-view-sr-status" aria-live="polite">
              {copyState === "copied"
                ? `Copied ${path}:${selectedLine} to clipboard.`
                : ""}
            </span>
          </div>
          {isDiffMode ? (
            <div
              className="code-view-layout-toggle"
              role="group"
              aria-label="Diff layout"
            >
              {inlineFallback ? (
                <span
                  className="code-view-badge"
                  data-kind="narrow-inline"
                  title={`Side-by-side resumes when the code pane is wider than ${monacoSideBySideBreakpointPx} px (hide explanation or widen the window).`}
                >
                  Inline below {monacoSideBySideBreakpointPx} px
                </span>
              ) : null}
              <button
                type="button"
                aria-pressed={diffLayout === "sideBySide"}
                onClick={() => onDiffLayoutChange("sideBySide")}
              >
                Side-by-side
              </button>
              <button
                type="button"
                aria-pressed={diffLayout === "inline"}
                onClick={() => onDiffLayoutChange("inline")}
              >
                Inline
              </button>
            </div>
          ) : null}
        </div>
      </div>
      <p className="code-view-editor-note" id={vsCodeNoteId}>
        {vsCodeNote}
      </p>
    </header>
  );
}
