import { useEffect, useRef } from "react";
import type { ActionError } from "../../Actions/Models/ActionError";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import { Icon, type IconName } from "../../Visuals/Components/Icon";
import type { AnalysisFact } from "../Models/AnalysisFact";
import type { AnalysisRunSummary } from "../Models/AnalysisRunSummary";
import type { AnalysisActiveStage } from "../Models/AnalysisRunState";
import { ANALYSIS_ACTIVE_STAGE_ORDER } from "../Models/AnalysisRunState";
import type { AnalysisTerminalSummary } from "../Models/AnalysisTerminalSummary";
import { shortenTargetRef } from "./shortenTargetRef";

type StageStatus = "complete" | "active" | "pending";

type RunTone = "running" | "verified" | "warning" | "danger" | "unknown";

type FactTone = "verified" | "warning" | "neutral";

interface StageCopy {
  readonly label: string;
  readonly description: string;
}

interface RunStatus {
  readonly heading: string;
  readonly detail: string;
  readonly tone: RunTone;
}

interface FactPresentation {
  readonly label: string;
  readonly icon: IconName;
  readonly tone: FactTone;
}

export interface AnalysisProgressViewProps {
  readonly summary: AnalysisRunSummary | null;
  readonly error: ActionError | null;
  readonly actionError: ActionError | null;
  readonly attached: boolean;
  readonly retrying: boolean;
  readonly onRetry: () => void;
  readonly onRetryRun: () => void;
  readonly onCancel: () => void;
  readonly onDismissActionError: () => void;
  readonly onReturnToSetup: () => void;
}

export function AnalysisProgressView({
  summary,
  error,
  actionError,
  attached,
  retrying,
  onRetry,
  onRetryRun,
  onCancel,
  onDismissActionError,
  onReturnToSetup,
}: AnalysisProgressViewProps) {
  const sectionRef = useRef<HTMLElement>(null);

  useEffect(() => {
    const section = sectionRef.current;
    if (section !== null && !section.contains(document.activeElement)) {
      section.focus();
    }
  }, []);

  const focusContainer = (): void => {
    sectionRef.current?.focus();
  };

  if (error !== null) {
    return (
      <section
        ref={sectionRef}
        tabIndex={-1}
        className="analysis-progress"
        aria-label="Analysis progress"
      >
        <ActionAlert error={error}>
          <button
            type="button"
            onClick={() => {
              focusContainer();
              onRetry();
            }}
          >
            <Icon name="refresh" />
            Retry
          </button>
          <button type="button" onClick={onReturnToSetup}>
            <Icon name="currentChange" />
            Back to repository setup
          </button>
        </ActionAlert>
      </section>
    );
  }

  if (summary === null) {
    return (
      <section
        ref={sectionRef}
        tabIndex={-1}
        className="analysis-progress"
        aria-label="Analysis progress"
      >
        <p className="workspace-progress" aria-live="polite">
          <Icon name="refresh" />
          Loading analysis run…
        </p>
      </section>
    );
  }

  const isTerminalOrInterrupted =
    summary.terminal !== null || summary.state === "interrupted";
  const canRetryRun =
    summary.state === "cancelled" ||
    summary.state === "failed" ||
    summary.state === "interrupted";
  const currentStageIndex = ANALYSIS_ACTIVE_STAGE_ORDER.findIndex(
    (stage) => stage === summary.state,
  );
  const status = describeRunStatus(summary);

  return (
    <section
      ref={sectionRef}
      tabIndex={-1}
      className="analysis-progress"
      aria-labelledby="analysis-progress-heading"
    >
      <header className="analysis-progress-hero">
        <div className="analysis-progress-heading">
          <p className="eyebrow">Analysis run</p>
          <h2 id="analysis-progress-heading">{status.heading}</h2>
          <p className="workspace-description">{status.detail}</p>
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
      </header>
      {attached && !isTerminalOrInterrupted ? (
        <p className="analysis-attachment-notice" role="status">
          <Icon name="info" />
          <span>
            This analysis run was already in progress for this repository.
            ChangeLens reattached to it instead of starting a new one.
          </span>
        </p>
      ) : null}
      {actionError !== null ? (
        <ActionAlert error={actionError}>
          <button
            type="button"
            onClick={() => {
              focusContainer();
              onDismissActionError();
            }}
          >
            Dismiss
          </button>
        </ActionAlert>
      ) : null}
      <div className="analysis-progress-layout">
        <section className="analysis-stage-track" aria-label="Analysis stages">
          <ol className="analysis-stages">
            {ANALYSIS_ACTIVE_STAGE_ORDER.map((stage, index) => {
              const stageStatus = describeStageStatus(
                index,
                currentStageIndex,
                summary,
              );
              const copy = describeStage(stage);
              return (
                <li
                  key={stage}
                  className="analysis-stage-item"
                  data-status={stageStatus}
                  aria-current={stageStatus === "active" ? "step" : undefined}
                >
                  {stageStatus === "active" ? (
                    <span
                      className="analysis-stage-shimmer"
                      aria-hidden="true"
                    />
                  ) : null}
                  <span className="analysis-stage-marker" aria-hidden="true">
                    {stageStatus === "complete" ? (
                      <Icon name="check" />
                    ) : (
                      <>
                        {stageStatus === "active" ? (
                          <span className="analysis-stage-pulse" />
                        ) : null}
                        <span className="analysis-stage-dot" />
                      </>
                    )}
                  </span>
                  <span className="analysis-stage-copy">
                    <strong>{copy.label}</strong>
                    <span>{copy.description}</span>
                  </span>
                </li>
              );
            })}
          </ol>
          {isTerminalOrInterrupted ? (
            <section
              className="analysis-terminal-card"
              data-tone={status.tone}
              role={status.tone === "danger" ? "alert" : "status"}
            >
              <div className="analysis-terminal-header">
                <span className="analysis-terminal-icon" aria-hidden="true">
                  <Icon name={statusIconName(status.tone)} />
                </span>
                <div className="analysis-terminal-copy">
                  <strong>{status.heading}</strong>
                  <p>{status.detail}</p>
                  {summary.terminal?.kind === "failed" ? (
                    <p className="analysis-failure-code">
                      <span>Code:</span>
                      <code>{summary.terminal.failureCode}</code>
                    </p>
                  ) : null}
                </div>
              </div>
              <div className="analysis-run-actions">
                {canRetryRun ? (
                  <button
                    className="primary-button"
                    type="button"
                    disabled={retrying}
                    data-retrying={retrying}
                    onClick={() => {
                      focusContainer();
                      onRetryRun();
                    }}
                  >
                    <Icon name="refresh" />
                    {retrying ? "Retrying…" : "Retry"}
                  </button>
                ) : null}
                <button
                  className={
                    canRetryRun ? "secondary-button" : "primary-button"
                  }
                  type="button"
                  disabled={retrying}
                  onClick={onReturnToSetup}
                >
                  <Icon name="currentChange" />
                  Back to repository setup
                </button>
              </div>
            </section>
          ) : (
            <div className="analysis-active-footer">
              {summary.cancellationRequested ? (
                <p
                  className="analysis-run-status"
                  data-tone="warning"
                  role="status"
                >
                  <Icon name="warning" />
                  <span>
                    Waiting for the engine to stop this run at a safe point.
                  </span>
                </p>
              ) : null}
              <div className="analysis-run-actions">
                <button
                  className="secondary-button"
                  type="button"
                  disabled={summary.cancellationRequested}
                  onClick={() => {
                    focusContainer();
                    onCancel();
                  }}
                >
                  <Icon name="conflict" />
                  {summary.cancellationRequested
                    ? "Cancelling…"
                    : "Cancel analysis"}
                </button>
              </div>
            </div>
          )}
        </section>
        <aside className="analysis-fact-rail" aria-label="Discovered so far">
          <header className="analysis-fact-rail-header">
            <span className="analysis-fact-rail-icon" aria-hidden="true">
              <Icon name="compare" />
            </span>
            <h3>Discovered so far</h3>
          </header>
          {summary.facts.length === 0 ? (
            <p className="analysis-facts-empty">
              Facts appear here as ChangeLens reads the captured snapshot.
            </p>
          ) : (
            <ul className="analysis-facts">
              {summary.facts.map((fact) => {
                const presentation = describeFact(fact);
                return (
                  <li
                    key={fact.kind}
                    className="analysis-fact-card"
                    data-tone={presentation.tone}
                  >
                    <div className="analysis-fact-row">
                      <span className="analysis-fact-label">
                        <Icon name={presentation.icon} />
                        <span>{presentation.label}</span>
                      </span>
                      <span className="analysis-fact-count">{fact.count}</span>
                    </div>
                    {fact.detail === null ? null : (
                      <p className="analysis-fact-detail">{fact.detail}</p>
                    )}
                  </li>
                );
              })}
            </ul>
          )}
        </aside>
      </div>
    </section>
  );
}

function describeStageStatus(
  index: number,
  currentStageIndex: number,
  summary: AnalysisRunSummary,
): StageStatus {
  if (
    summary.state === "completed" ||
    summary.state === "completedWithLimitations"
  ) {
    return "complete";
  }
  if (
    summary.state === "cancelled" ||
    summary.state === "failed" ||
    summary.state === "interrupted"
  ) {
    return index < completedStagesBeforeStop(summary) ? "complete" : "pending";
  }
  if (index < currentStageIndex) return "complete";
  return index === currentStageIndex ? "active" : "pending";
}

/**
 * Counts the stages that finished before a cancelled, failed, or interrupted
 * run stopped. Capture is judged by its recorded timestamp; later stages are
 * judged by the facts the engine persisted as each stage advanced.
 */
function completedStagesBeforeStop(summary: AnalysisRunSummary): number {
  if (summary.capturedAt === null) {
    return 0;
  }
  const facts = new Set(summary.facts.map((fact) => fact.kind));
  if (facts.has("validationRemovals")) {
    return 5;
  }
  if (facts.has("disclosedEvidenceNodes")) {
    return 4;
  }
  if (facts.has("changedSymbolsExtracted")) {
    return 3;
  }
  if (facts.has("repositoryStackDetected")) {
    return 2;
  }
  return 1;
}

function describeStage(stage: AnalysisActiveStage): StageCopy {
  switch (stage) {
    case "capturing":
      return {
        label: "Change captured",
        description: "Recording an immutable snapshot of this comparison.",
      };
    case "understandingRepository":
      return {
        label: "Repository understood",
        description: "Profiling the stack and locating the changed symbols.",
      };
    case "collectingEvidence":
      return {
        label: "Evidence collected",
        description: "Selecting and quoting the code that explains the change.",
      };
    case "connectingEvidence":
      return {
        label: "Evidence connected",
        description: "Linking related tests and ranking the supporting code.",
      };
    case "assemblingStory":
      return {
        label: "Change story assembled",
        description: "Drafting the reading model from the collected evidence.",
      };
    case "validatingAndPublishing":
      return {
        label: "Evidence references validated",
        description: "Checking every citation and publishing the run.",
      };
  }
}

function describeRunStatus(summary: AnalysisRunSummary): RunStatus {
  if (summary.state === "interrupted") {
    return {
      heading: "Analysis interrupted",
      detail:
        "An earlier engine session stopped before this run reached a result.",
      tone: "unknown",
    };
  }

  if (summary.terminal === null) {
    return summary.cancellationRequested
      ? {
          heading: "Cancelling analysis",
          detail: "Waiting for the engine to stop this run at a safe point.",
          tone: "warning",
        }
      : {
          heading: "Analyzing current change",
          detail:
            "ChangeLens is reading the captured snapshot for this comparison.",
          tone: "running",
        };
  }

  return describeTerminalStatus(
    summary.terminal,
    summary.readingModel !== null,
  );
}

function describeTerminalStatus(
  terminal: AnalysisTerminalSummary,
  readingModelShown: boolean,
): RunStatus {
  switch (terminal.kind) {
    case "completed":
      return {
        heading: "Analysis complete",
        detail: "Every stage finished and the run is stored locally.",
        tone: "verified",
      };
    case "completedWithLimitations":
      return {
        heading: "Analysis complete with limitations",
        detail: readingModelShown
          ? `${terminal.limitationCount} analysis ${pluralize("step", terminal.limitationCount)} finished with limitations; the limitations are listed below.`
          : `${terminal.limitationCount} analysis ${pluralize("step", terminal.limitationCount)} finished with limitations. Reading details are not available for this run.`,
        tone: "warning",
      };
    case "cancelled":
      return {
        heading: "Analysis cancelled",
        detail: "The run stopped at your request and kept no partial result.",
        tone: "unknown",
      };
    case "failed":
      return {
        heading: "Analysis failed",
        detail: "The engine stopped before completing this analysis run.",
        tone: "danger",
      };
  }
}

function statusIconName(tone: RunTone): IconName {
  switch (tone) {
    case "running":
      return "refresh";
    case "verified":
      return "check";
    case "warning":
      return "warning";
    case "danger":
      return "conflict";
    case "unknown":
      return "info";
  }
}

const factPresentations: Readonly<Record<string, FactPresentation>> = {
  changedFilesCaptured: {
    label: "Changed files captured",
    icon: "file",
    tone: "verified",
  },
  excludedUncommittedFiles: {
    label: "Uncommitted files excluded",
    icon: "warning",
    tone: "warning",
  },
  repositoryStackDetected: {
    label: "Repository stack detected",
    icon: "branch",
    tone: "verified",
  },
  changedSymbolsExtracted: {
    label: "Changed symbols extracted",
    icon: "file",
    tone: "verified",
  },
  relatedTestsLinked: {
    label: "Related tests linked",
    icon: "shield",
    tone: "verified",
  },
  correspondenceCandidates: {
    label: "Unchanged files ranked",
    icon: "branch",
    tone: "verified",
  },
  disclosedEvidenceNodes: {
    label: "Evidence nodes disclosed",
    icon: "shield",
    tone: "verified",
  },
  validationRemovals: {
    label: "Draft items removed",
    icon: "info",
    tone: "neutral",
  },
};

function describeFact(fact: AnalysisFact): FactPresentation {
  return (
    factPresentations[fact.kind] ?? {
      label: splitCamelCase(fact.kind),
      icon: "info",
      tone: "neutral",
    }
  );
}

function splitCamelCase(value: string): string {
  return value
    .replace(/([a-z0-9])([A-Z])/g, "$1 $2")
    .replace(/^./, (character) => character.toUpperCase());
}

function pluralize(word: string, count: number): string {
  return count === 1 ? word : `${word}s`;
}
