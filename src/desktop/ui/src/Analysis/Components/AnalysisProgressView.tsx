import { useEffect, useRef, type ReactNode } from "react";
import type { ActionError } from "../../Actions/Models/ActionError";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import { Icon, type IconName } from "../../Visuals/Components/Icon";
import type { AnalysisFact } from "../Models/AnalysisFact";
import type { AnalysisRunSummary } from "../Models/AnalysisRunSummary";
import type { AnalysisActiveStage } from "../Models/AnalysisRunState";
import { ANALYSIS_ACTIVE_STAGE_ORDER } from "../Models/AnalysisRunState";
import { describeAnalysisFailureCode } from "../Services/describeAnalysisFailureCode";

type StageStatus = "complete" | "active" | "pending" | "failed";

type RunTone = "running" | "verified" | "warning" | "danger" | "unknown";

type FactTone = "verified" | "warning" | "neutral";

interface StageLabels {
  readonly complete: string;
  readonly active: string;
  readonly pending: string;
  readonly failed: string;
  readonly description: string;
}

interface RunHeaderCopy {
  readonly heading: string;
  readonly subtitle: string;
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
  readonly onDismissActionError: () => void;
  readonly onReturnToSetup: () => void;
  readonly providerNotice?: ReactNode;
}

export function AnalysisProgressView({
  summary,
  error,
  actionError,
  attached,
  retrying,
  onRetry,
  onRetryRun,
  onDismissActionError,
  onReturnToSetup,
  providerNotice = null,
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
            className="primary-button"
            type="button"
            onClick={() => {
              focusContainer();
              onRetry();
            }}
          >
            <Icon name="refresh" />
            Retry
          </button>
          <button
            className="secondary-button"
            type="button"
            onClick={onReturnToSetup}
          >
            <Icon name="sliders" />
            Configure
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
  const completedBeforeStop = completedStagesBeforeStop(summary);
  const headerCopy = describeRunHeader(
    summary,
    currentStageIndex,
    completedBeforeStop,
  );
  const terminalBody = describeTerminalAlert(summary);

  return (
    <section
      ref={sectionRef}
      tabIndex={-1}
      className="analysis-progress"
      aria-labelledby="analysis-progress-heading"
    >
      <header className="progress-page-header">
        <div className="progress-page-heading">
          <p className="eyebrow">Analysis run</p>
          <h2 id="analysis-progress-heading">{headerCopy.heading}</h2>
          <p className="progress-page-subtitle tabular-nums">
            {headerCopy.subtitle}
          </p>
        </div>
      </header>

      {attached && !isTerminalOrInterrupted ? (
        <p className="analysis-attachment-notice" role="status">
          <Icon name="info" />
          <span>
            Reattached to an analysis run that was already in progress for this
            repository.
          </span>
        </p>
      ) : null}

      {summary.cancellationRequested && !isTerminalOrInterrupted ? (
        <p
          className="analysis-attachment-notice"
          data-tone="warning"
          role="status"
        >
          <Icon name="warning" />
          <span>Waiting for the engine to stop this run at a safe point.</span>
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
                completedBeforeStop,
                summary,
              );
              const copy = describeStage(stage);
              const label = copy[stageStatus];
              return (
                <li
                  key={stage}
                  className="analysis-stage-item"
                  data-status={stageStatus}
                  aria-current={stageStatus === "active" ? "step" : undefined}
                >
                  <span className="analysis-stage-marker" aria-hidden="true">
                    {stageStatus === "complete" ? (
                      <Icon name="check" />
                    ) : stageStatus === "failed" ? (
                      <Icon name="alertOctagon" />
                    ) : stageStatus === "active" ? (
                      <span className="analysis-stage-pulse-dot" />
                    ) : (
                      <span className="analysis-stage-hollow-dot" />
                    )}
                  </span>
                  <span className="analysis-stage-copy">
                    <span className="analysis-stage-title-row">
                      <strong>{label}</strong>
                      <span className="analysis-stage-step tabular-nums">
                        {index + 1}/{ANALYSIS_ACTIVE_STAGE_ORDER.length}
                      </span>
                    </span>
                    <span className="analysis-stage-description">
                      {copy.description}
                    </span>
                  </span>
                </li>
              );
            })}
          </ol>

          {isTerminalOrInterrupted && terminalBody !== null ? (
            <section
              className="analysis-terminal-card"
              data-tone={headerCopy.tone}
              role={headerCopy.tone === "danger" ? "alert" : "status"}
            >
              <div className="analysis-terminal-header">
                <span className="analysis-terminal-icon" aria-hidden="true">
                  <Icon name={statusIconName(headerCopy.tone)} />
                </span>
                <div className="analysis-terminal-copy">
                  <strong>{terminalBody.title}</strong>
                  <p>{terminalBody.summary}</p>
                  {terminalBody.nextStep !== null ? (
                    <p className="analysis-terminal-next-step">
                      {terminalBody.nextStep}
                    </p>
                  ) : null}
                  {terminalBody.failureCode !== null ? (
                    <p className="analysis-failure-code">
                      <span>Code:</span>
                      <code>{terminalBody.failureCode}</code>
                    </p>
                  ) : null}
                </div>
              </div>
              {providerNotice}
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
                    <Icon name={retrying ? "refresh" : "play"} />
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
                  <Icon name="sliders" />
                  Configure
                </button>
              </div>
            </section>
          ) : null}
        </section>

        <aside className="analysis-fact-rail" aria-label="Discovered so far">
          <header className="analysis-fact-rail-header">
            <span className="eyebrow">Discovered so far</span>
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
                    className="analysis-fact-row-item"
                    data-tone={presentation.tone}
                  >
                    <div className="analysis-fact-row">
                      <span className="analysis-fact-label">
                        <Icon name={presentation.icon} />
                        <span>{presentation.label}</span>
                      </span>
                      <span className="analysis-fact-count tabular-nums">
                        {fact.count}
                      </span>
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
  completedBeforeStop: number,
  summary: AnalysisRunSummary,
): StageStatus {
  if (
    summary.state === "completed" ||
    summary.state === "completedWithLimitations"
  ) {
    return "complete";
  }
  if (summary.state === "failed") {
    const failedIndex = Math.min(
      completedBeforeStop,
      ANALYSIS_ACTIVE_STAGE_ORDER.length - 1,
    );
    if (index < failedIndex) return "complete";
    if (index === failedIndex) return "failed";
    return "pending";
  }
  if (summary.state === "cancelled" || summary.state === "interrupted") {
    return index < completedBeforeStop ? "complete" : "pending";
  }
  if (index < currentStageIndex) return "complete";
  return index === currentStageIndex ? "active" : "pending";
}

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
  if (facts.has("changedSymbolsExtracted") || facts.has("relatedTestsLinked")) {
    return 3;
  }
  if (facts.has("repositoryStackDetected")) {
    return 2;
  }
  return 1;
}

function describeStage(stage: AnalysisActiveStage): StageLabels {
  switch (stage) {
    case "capturing":
      return {
        complete: "Change captured",
        active: "Capturing change…",
        pending: "Capture change",
        failed: "Change capture failed",
        description: "Recording an immutable snapshot of this comparison.",
      };
    case "understandingRepository":
      return {
        complete: "Repository understood",
        active: "Understanding repository…",
        pending: "Understand repository",
        failed: "Repository understanding failed",
        description: "Profiling the stack and locating changed symbols.",
      };
    case "collectingEvidence":
      return {
        complete: "Evidence collected",
        active: "Collecting evidence…",
        pending: "Collect evidence",
        failed: "Evidence collection failed",
        description: "Selecting and quoting code that explains the change.",
      };
    case "connectingEvidence":
      return {
        complete: "Evidence & tests connected",
        active: "Connecting evidence & tests…",
        pending: "Connect evidence & tests",
        failed: "Connecting evidence & tests failed",
        description: "Linking related tests and ranking supporting code.",
      };
    case "assemblingStory":
      return {
        complete: "Change story assembled",
        active: "Assembling change story…",
        pending: "Assemble change story",
        failed: "Assembling change story failed",
        description: "Drafting the reading model and findings from evidence.",
      };
    case "validatingAndPublishing":
      return {
        complete: "Citations validated",
        active: "Validating citations…",
        pending: "Validate citations",
        failed: "Citation validation failed",
        description: "Checking every citation and publishing the run.",
      };
  }
}

function describeRunHeader(
  summary: AnalysisRunSummary,
  currentStageIndex: number,
  completedBeforeStop: number,
): RunHeaderCopy {
  const total = ANALYSIS_ACTIVE_STAGE_ORDER.length;
  if (summary.state === "interrupted") {
    return {
      heading: "Analysis interrupted",
      subtitle: `Stopped after ${completedBeforeStop} of ${total} stages in an earlier engine session.`,
      tone: "unknown",
    };
  }

  if (summary.terminal === null) {
    if (summary.cancellationRequested) {
      return {
        heading: "Cancelling analysis",
        subtitle: `Stopping safely at stage ${Math.max(1, currentStageIndex + 1)} of ${total}.`,
        tone: "warning",
      };
    }
    const stageNumber = Math.max(1, currentStageIndex + 1);
    const activeStage =
      ANALYSIS_ACTIVE_STAGE_ORDER[currentStageIndex] ?? "capturing";
    return {
      heading: `Analyzing ${summary.repository.displayName}`,
      subtitle: `Stage ${stageNumber} of ${total} · ${describeStage(activeStage).active}`,
      tone: "running",
    };
  }

  switch (summary.terminal.kind) {
    case "completed":
      return {
        heading: "Analysis complete",
        subtitle: `All ${total} stages finished and stored locally.`,
        tone: "verified",
      };
    case "completedWithLimitations":
      return {
        heading: "Analysis complete with limitations",
        subtitle: `${summary.terminal.limitationCount} ${pluralize("step", summary.terminal.limitationCount)} finished with limitations.`,
        tone: "warning",
      };
    case "cancelled":
      return {
        heading: "Analysis cancelled",
        subtitle: `Stopped at your request after ${completedBeforeStop} of ${total} stages.`,
        tone: "unknown",
      };
    case "failed": {
      const failedStep = Math.min(completedBeforeStop + 1, total);
      return {
        heading: "Analysis failed",
        subtitle: `Stopped at stage ${failedStep} of ${total}.`,
        tone: "danger",
      };
    }
  }
}

interface TerminalAlertCopy {
  readonly title: string;
  readonly summary: string;
  readonly nextStep: string | null;
  readonly failureCode: string | null;
}

function describeTerminalAlert(
  summary: AnalysisRunSummary,
): TerminalAlertCopy | null {
  if (summary.state === "interrupted") {
    return {
      title: "Earlier engine session stopped",
      summary:
        "This run did not reach a result before the previous engine process exited.",
      nextStep: "Retry to start a fresh analysis of the current comparison.",
      failureCode: null,
    };
  }
  if (summary.terminal === null) return null;

  switch (summary.terminal.kind) {
    case "failed": {
      const copy = describeAnalysisFailureCode(summary.terminal.failureCode);
      return {
        title: "Could not complete analysis",
        summary: copy.summary,
        nextStep: copy.nextStep,
        failureCode: summary.terminal.failureCode,
      };
    }
    case "cancelled":
      return {
        title: "Run cancelled",
        summary: "No partial result was saved for this cancelled run.",
        nextStep: "Retry to run again, or return to Configure.",
        failureCode: null,
      };
    case "completed":
      return {
        title: "Run stored locally",
        summary: "Reading model is not available for this run.",
        nextStep: "Return to Configure to start a new run.",
        failureCode: null,
      };
    case "completedWithLimitations":
      return {
        title: "Completed with limitations",
        summary:
          "Reading details are not available for this run, and one or more steps finished with limitations.",
        nextStep: "Return to Configure to review the comparison.",
        failureCode: null,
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
      return "alertOctagon";
    case "unknown":
      return "info";
  }
}

const factPresentations: Readonly<Record<string, FactPresentation>> = {
  changedFilesCaptured: {
    label: "Changed files",
    icon: "file",
    tone: "verified",
  },
  excludedUncommittedFiles: {
    label: "Uncommitted excluded",
    icon: "warning",
    tone: "warning",
  },
  repositoryStackDetected: {
    label: "Detected stack",
    icon: "layers",
    tone: "verified",
  },
  changedSymbolsExtracted: {
    label: "Changed symbols",
    icon: "file",
    tone: "verified",
  },
  relatedTestsLinked: {
    label: "Linked tests",
    icon: "shield",
    tone: "verified",
  },
  correspondenceCandidates: {
    label: "Supporting files ranked",
    icon: "branch",
    tone: "verified",
  },
  disclosedEvidenceNodes: {
    label: "Evidence quotes",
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
