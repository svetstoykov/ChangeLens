import { useRef } from "react";
import { AnalysisStartControl } from "../../Analysis/Components/AnalysisStartControl";
import type { AnalysisStartRequest } from "../../Analysis/Models/AnalysisStartRequest";
import type { AnalysisStartOutcome } from "../../Analysis/Models/AnalysisStartOutcome";
import type { ComparisonClient } from "../Interfaces/ComparisonClient";
import { useComparisonController } from "../Hooks/useComparisonController";
import type { RepositoryDescriptor } from "../../Repositories/Models/RepositoryDescriptor";
import type { ActionError } from "../../Actions/Models/ActionError";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { LastAnalysisResult } from "../Models/LastAnalysisResult";
import { ComparisonSummary } from "./ComparisonSummary";
import { FreshnessControl } from "./FreshnessControl";
import { LastAnalysisLink } from "./LastAnalysisLink";
import { TargetCombobox, type TargetComboboxHandle } from "./TargetCombobox";
import { Icon } from "../../Visuals/Components/Icon";
import type { AnalysisStartBlockedReason } from "../../Analysis/Models/AnalysisStartBlockedReason";
import { comparisonErrorCodes } from "../Constants/comparisonErrorCodes";

interface RepositoryWorkspaceProps {
  readonly repository: RepositoryDescriptor;
  readonly preferredTarget: string | null;
  readonly comparisonClient: ComparisonClient;
  readonly startingAnalysis: boolean;
  readonly analysisError: ActionError | null;
  readonly lastAnalysis: LastAnalysisResult | null;
  readonly onRepositoryRefreshed: (repository: RepositoryDescriptor) => void;
  readonly onStartAnalysis: (
    request: AnalysisStartRequest,
  ) => Promise<AnalysisStartOutcome>;
  readonly onDismissAnalysisError: () => void;
  readonly onOpenLastAnalysis: (runId: string) => void;
}

export function RepositoryWorkspace({
  repository,
  preferredTarget,
  comparisonClient,
  startingAnalysis,
  analysisError,
  lastAnalysis,
  onRepositoryRefreshed,
  onStartAnalysis,
  onDismissAnalysisError,
  onOpenLastAnalysis,
}: RepositoryWorkspaceProps) {
  const comboboxRef = useRef<TargetComboboxHandle>(null);
  const summaryHeadingRef = useRef<HTMLHeadingElement>(null);
  const analysisHeadingRef = useRef<HTMLHeadingElement>(null);
  const controller = useComparisonController({
    repository,
    preferredTarget,
    comparisonClient,
    onRepositoryRefreshed,
  });
  const { state } = controller;
  const errorCode = state.error?.errors[0].code;
  const canRetryError =
    errorCode === comparisonErrorCodes.timedOut ||
    errorCode === comparisonErrorCodes.inspectionFailed;
  const discoveryFailed =
    state.errorSource === "discovery" &&
    errorCode !== comparisonErrorCodes.invalidTargetQuery;
  const isTargetError =
    state.errorSource === "discovery" || state.errorSource === "preparation";
  const headName =
    repository.head.kind === "branch" ? repository.head.name : "Detached HEAD";
  const preparedComparison = state.preparedComparison;
  const startBlockedReason: AnalysisStartBlockedReason | null =
    preparedComparison === null ||
    state.freshness !== "current" ||
    state.isPreparing ||
    state.isRefreshing
      ? "comparisonNotReady"
      : preparedComparison.readiness.state === "conflicts"
        ? "conflicts"
        : preparedComparison.readiness.state === "empty" ||
            preparedComparison.currentWorkCommitCount === 0
          ? "noCommittedChanges"
          : null;

  const comparisonAlert = state.error ? (
    <ActionAlert error={state.error}>
      {errorCode === comparisonErrorCodes.invalidTargetQuery ? (
        <button
          type="button"
          onClick={() => {
            comboboxRef.current?.focusInput({ expand: false });
            controller.resetSearch();
          }}
        >
          Reset search
        </button>
      ) : null}
      {discoveryFailed ? (
        <button
          type="button"
          onClick={() => {
            comboboxRef.current?.focusInput({ expand: false });
            controller.retryDiscovery();
          }}
        >
          Retry loading targets
        </button>
      ) : null}
      {canRetryError && state.errorSource === "preparation" ? (
        <button
          type="button"
          onClick={() => {
            comboboxRef.current?.focusInput({ expand: false });
            controller.retryPreparation();
          }}
        >
          Retry preparation
        </button>
      ) : null}
      {canRetryError && state.errorSource === "refresh" ? (
        <button
          type="button"
          onClick={() => {
            summaryHeadingRef.current?.focus();
            controller.refresh();
          }}
        >
          Retry refresh
        </button>
      ) : null}
      {canRetryError && state.errorSource === "remoteBaseline" ? (
        <button
          type="button"
          onClick={() => {
            summaryHeadingRef.current?.focus();
            controller.refreshRemoteBaseline();
          }}
        >
          Retry refresh
        </button>
      ) : null}
    </ActionAlert>
  ) : null;

  async function startAnalysis(changeContext: string | null): Promise<void> {
    if (preparedComparison === null) return;
    const outcome = await onStartAnalysis({
      target: preparedComparison.target.fullName,
      freshnessToken: preparedComparison.freshnessToken,
      changeContext,
    });
    if (outcome === "stale") controller.refresh();
  }

  return (
    <section
      className="repository-workspace"
      aria-labelledby="repository-workspace-heading"
    >
      <header className="workspace-hero">
        <div className="workspace-heading">
          <h2 id="repository-workspace-heading">Prepare your comparison</h2>
          <p className="workspace-description">
            Choose a baseline and add context before ChangeLens analyzes the
            work in this repository.
          </p>
        </div>
        <section className="workspace-repository" aria-label="Repository">
          <span className="workspace-repository-icon">
            <Icon name="folder" />
          </span>
          <span className="workspace-repository-copy">
            <strong>{repository.name}</strong>
            <code title={repository.canonicalPath}>
              {repository.canonicalPath}
            </code>
          </span>
          <span className="workspace-head" title={headName}>
            <Icon
              name={repository.head.kind === "branch" ? "branch" : "detached"}
            />
            <code>{headName}</code>
          </span>
        </section>
      </header>
      {lastAnalysis !== null ? (
        <LastAnalysisLink
          result={lastAnalysis}
          disabled={startingAnalysis}
          onOpen={onOpenLastAnalysis}
        />
      ) : null}
      <div className="comparison-layout">
        <section className="comparison-setup" aria-label="Comparison setup">
          <TargetCombobox
            comboboxRef={comboboxRef}
            targets={state.targets}
            selectedTarget={state.selectedTarget}
            query={state.query}
            nextCursor={state.nextCursor}
            unsupportedTargetCount={state.unsupportedTargetCount}
            isDiscovering={state.isDiscovering}
            discoveryFailed={discoveryFailed}
            alert={isTargetError ? comparisonAlert : null}
            onQueryChange={controller.setQuery}
            onSelect={controller.selectTarget}
            onLoadMore={controller.loadMore}
          />
          {isTargetError ? null : comparisonAlert}
          {analysisError !== null ? (
            <ActionAlert error={analysisError}>
              <button
                type="button"
                onClick={() => {
                  analysisHeadingRef.current?.focus();
                  onDismissAnalysisError();
                }}
              >
                Dismiss
              </button>
            </ActionAlert>
          ) : null}
          <AnalysisStartControl
            headingRef={analysisHeadingRef}
            blockedReason={startBlockedReason}
            starting={startingAnalysis}
            onStart={(changeContext) => void startAnalysis(changeContext)}
          />
        </section>
        <section
          className="current-change-facts"
          aria-label="Current change facts"
        >
          {state.isPreparing ? (
            <p className="workspace-progress" role="status">
              <Icon name="refresh" />
              Preparing comparison…
            </p>
          ) : null}
          {state.isRefreshing &&
          !state.isPreparing &&
          state.remoteBaseline !== "refreshing" ? (
            <p className="workspace-progress" role="status">
              <Icon name="refresh" />
              Refreshing comparison…
            </p>
          ) : null}
          <ComparisonSummary
            headingRef={summaryHeadingRef}
            preparedComparison={state.preparedComparison}
            freshness={state.freshness}
            preparationFailedTarget={
              state.errorSource === "preparation"
                ? (state.selectedTarget?.name ?? null)
                : null
            }
            remoteBaseline={state.remoteBaseline}
            onRefreshRemoteBaseline={controller.refreshRemoteBaseline}
            onCancelRemoteBaselineRefresh={
              controller.cancelRemoteBaselineRefresh
            }
          />
          <FreshnessControl
            freshness={state.freshness}
            hasTarget={state.selectedTarget !== null}
            isBusy={state.isPreparing || state.isRefreshing}
            onRefresh={controller.refresh}
          />
        </section>
      </div>
    </section>
  );
}
