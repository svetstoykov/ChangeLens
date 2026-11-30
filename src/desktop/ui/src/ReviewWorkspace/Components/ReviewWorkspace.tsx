import { useMemo } from "react";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { ActionError } from "../../Actions/Models/ActionError";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { AnalysisRunSummary } from "../../Analysis/Models/AnalysisRunSummary";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { Icon } from "../../Visuals/Components/Icon";
import { buildClaimQuoteIndex } from "../Services/buildClaimQuoteIndex";
import { projectReviewOverview } from "../Services/projectReviewOverview";
import { AreaDetails } from "./AreaDetails";
import { ChangeOverview } from "./ChangeOverview";

export interface ReviewWorkspaceProps {
  readonly summary: AnalysisRunSummary;
  readonly model: ReadingModel;
  readonly actionError: ActionError | null;
  readonly onDismissActionError: () => void;
  readonly onReturnToSetup: () => void;
}

export function ReviewWorkspace({
  summary,
  model,
  actionError,
  onDismissActionError,
  onReturnToSetup,
}: ReviewWorkspaceProps) {
  const quoteIndex = useMemo(() => buildClaimQuoteIndex(model), [model]);
  const overview = useMemo(
    () => projectReviewOverview(summary, model, quoteIndex),
    [summary, model, quoteIndex],
  );

  return (
    <section className="review-workspace" aria-labelledby="review-heading">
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
      <ChangeOverview overview={overview} quoteIndex={quoteIndex} />
      <AreaDetails
        model={model}
        findingGroups={overview.findingGroups}
        quoteIndex={quoteIndex}
      />
    </section>
  );
}
