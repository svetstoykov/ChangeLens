import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { ActionError } from "../../Actions/Models/ActionError";

export type CodeViewStatePanelKind =
  | "loading"
  | "failed"
  | "withheld"
  | "binary"
  | "tooLarge"
  | "absent"
  | "unavailable";

export interface CodeViewStatePanelProps {
  readonly state: CodeViewStatePanelKind;
  readonly error: ActionError | null;
  readonly tooLargeSide: "before" | "after" | null;
  readonly hasEvidenceQuotes: boolean;
  readonly onRetryLoad: () => void;
  readonly onOpenEvidenceTab: () => void;
}

function stateMessage(state: CodeViewStatePanelKind): string {
  switch (state) {
    case "loading":
      return "Loading frozen file content…";
    case "failed":
      return "Frozen file content failed to load.";
    case "withheld":
      return "Withheld by path policy. Sensitive or restricted files are not shown in the code view.";
    case "binary":
      return "Binary file. Source text and line diffs are not available.";
    case "tooLarge":
      return "File exceeds the 512 KB code-view size limit and cannot be displayed here.";
    case "absent":
      return "This file is absent on both sides of the frozen comparison.";
    case "unavailable":
      return "Frozen file content is unavailable in the repository.";
  }
}

function tooLargeSideMessage(tooLargeSide: "before" | "after"): string {
  return tooLargeSide === "before"
    ? "The before side exceeds the limit."
    : "The after side exceeds the limit.";
}

export function CodeViewStatePanel({
  state,
  error,
  tooLargeSide,
  hasEvidenceQuotes,
  onRetryLoad,
  onOpenEvidenceTab,
}: CodeViewStatePanelProps) {
  const evidenceButton = hasEvidenceQuotes ? (
    <button
      type="button"
      className="code-view-state-evidence"
      onClick={onOpenEvidenceTab}
    >
      View quoted evidence
    </button>
  ) : null;

  if (state === "failed" && error !== null) {
    return (
      <div className="code-view-state" data-state={state}>
        <p className="code-view-state-message">{stateMessage(state)}</p>
        <ActionAlert error={error}>
          <button
            type="button"
            className="code-view-state-retry"
            onClick={onRetryLoad}
          >
            Retry
          </button>
          {evidenceButton}
        </ActionAlert>
      </div>
    );
  }

  return (
    <div className="code-view-state" data-state={state}>
      <p className="code-view-state-message">{stateMessage(state)}</p>
      {state === "tooLarge" && tooLargeSide !== null ? (
        <p className="code-view-state-detail">
          {tooLargeSideMessage(tooLargeSide)}
        </p>
      ) : null}
      {state === "loading" ? null : evidenceButton}
    </div>
  );
}
