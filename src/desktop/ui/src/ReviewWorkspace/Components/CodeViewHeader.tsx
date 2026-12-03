import { monacoSideBySideBreakpointPx } from "../Constants/monacoConstants";
import type { CodeViewMode } from "../Models/CodeViewMode";
import type { DiffLayoutMode } from "../Models/DiffLayoutMode";

export interface CodeViewHeaderProps {
  readonly path: string;
  readonly previousPath: string | null;
  readonly isChangedFile: boolean;
  readonly deletedFile: boolean;
  readonly mode: CodeViewMode;
  readonly diffLayout: DiffLayoutMode;
  readonly inlineFallback: boolean;
  readonly onDiffLayoutChange: (layout: DiffLayoutMode) => void;
}

export function CodeViewHeader({
  path,
  previousPath,
  isChangedFile,
  deletedFile,
  mode,
  diffLayout,
  inlineFallback,
  onDiffLayoutChange,
}: CodeViewHeaderProps) {
  const isDiffMode = mode === "keyChanges" || mode === "fullDiff";
  const renamed =
    previousPath !== null && previousPath !== "" && previousPath !== path;

  return (
    <header className="code-view-header">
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
      </p>
      <div className="code-view-badges">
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
    </header>
  );
}
