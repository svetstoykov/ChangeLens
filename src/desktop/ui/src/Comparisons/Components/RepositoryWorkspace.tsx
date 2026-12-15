import {
  useCallback,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from "react";
import type { TopbarComparison } from "../../AppShell";
import { AnalysisStartControl } from "../../Analysis/Components/AnalysisStartControl";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { AnalysisStartRequest } from "../../Analysis/Models/AnalysisStartRequest";
import type { AnalysisStartOutcome } from "../../Analysis/Models/AnalysisStartOutcome";
import type { ComparisonClient } from "../Interfaces/ComparisonClient";
import { useComparisonController } from "../Hooks/useComparisonController";
import { useTargetDiscovery } from "../Hooks/useTargetDiscovery";
import type { RepositoryDescriptor } from "../../Repositories/Models/RepositoryDescriptor";
import type { RepositoryHead } from "../../Repositories/Models/RepositoryHead";
import type { ActionError } from "../../Actions/Models/ActionError";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { LastAnalysisResult } from "../Models/LastAnalysisResult";
import type { ComparisonTarget } from "../Models/ComparisonTarget";
import {
  ComparisonSummary,
  RemoteBaselineBanner,
  SetupTechnicalDetails,
  UncommittedExclusionStrip,
} from "./ComparisonSummary";
import { FreshnessControl } from "./FreshnessControl";
import { LastAnalysisLink } from "./LastAnalysisLink";
import { TargetCombobox, type TargetComboboxHandle } from "./TargetCombobox";
import { Icon } from "../../Visuals/Components/Icon";
import type { AnalysisStartBlockedReason } from "../../Analysis/Models/AnalysisStartBlockedReason";
import { comparisonErrorCodes } from "../Constants/comparisonErrorCodes";

interface RepositoryWorkspaceProps {
  readonly repository: RepositoryDescriptor;
  readonly preferredTarget: string | null;
  readonly preferredSource: string | null;
  readonly comparisonClient: ComparisonClient;
  readonly startingAnalysis: boolean;
  readonly analysisError: ActionError | null;
  readonly lastAnalysis: LastAnalysisResult | null;
  readonly providerReady: boolean;
  readonly providerRow: ReactNode;
  readonly providerNotice: ReactNode;
  readonly onRepositoryRefreshed: (repository: RepositoryDescriptor) => void;
  readonly onTopbarComparisonChange?: (
    comparison: TopbarComparison | null,
  ) => void;
  readonly onStartAnalysis: (
    request: AnalysisStartRequest,
  ) => Promise<AnalysisStartOutcome>;
  readonly onDismissAnalysisError: () => void;
  readonly onOpenLastAnalysis: (runId: string) => void;
}

export function RepositoryWorkspace({
  repository,
  preferredTarget,
  preferredSource,
  comparisonClient,
  startingAnalysis,
  analysisError,
  lastAnalysis,
  providerReady,
  providerRow,
  providerNotice,
  onRepositoryRefreshed,
  onTopbarComparisonChange,
  onStartAnalysis,
  onDismissAnalysisError,
  onOpenLastAnalysis,
}: RepositoryWorkspaceProps) {
  const [changeContext, setChangeContext] = useState("");
  const comboboxRef = useRef<TargetComboboxHandle>(null);
  const analysisHeadingRef = useRef<HTMLLabelElement>(null);
  const controller = useComparisonController({
    repository,
    preferredTarget,
    preferredSource,
    comparisonClient,
    onRepositoryRefreshed,
  });
  const sourceDiscovery = useTargetDiscovery({
    comparisonClient,
    path: repository.canonicalPath,
  });
  const { state } = controller;
  const errorCode = state.error?.errors[0].code;
  const canRetryError =
    errorCode === comparisonErrorCodes.timedOut ||
    errorCode === comparisonErrorCodes.inspectionFailed;
  const discoveryFailed =
    state.errorSource === "discovery" &&
    errorCode !== comparisonErrorCodes.invalidTargetQuery;
  const currentBranchName =
    repository.head.kind === "branch" ? repository.head.name : null;
  const checkedOutSource = describeCheckedOutSource(repository.head);
  const selectedSource = state.selectedSource ?? checkedOutSource;
  const setupSourceLabel =
    state.selectedSource === null
      ? repository.head.kind === "branch"
        ? repository.head.name
        : "Detached HEAD"
      : shortenTargetRef(state.selectedSource.fullName);
  const preparedComparison = state.preparedComparison;
  const selectedTargetName = state.selectedTarget?.name ?? null;
  const selectedTargetFullName = state.selectedTarget?.fullName ?? null;
  const sourceOptions = [
    checkedOutSource,
    ...sourceDiscovery.targets.filter(
      (target) =>
        target.fullName !== checkedOutSource.fullName &&
        target.fullName !== selectedTargetFullName,
    ),
  ];
  const baselineOptions = state.targets.filter(
    (target) => target.fullName !== state.selectedSource?.fullName,
  );
  const checkedOutFullNames =
    preparedComparison?.source !== undefined &&
    preparedComparison.source.fullName === selectedSource.fullName &&
    preparedComparison.source.revision ===
      preparedComparison.repository.head.revision
      ? [checkedOutSource.fullName, preparedComparison.source.fullName]
      : [checkedOutSource.fullName];
  const topbarFreshness =
    state.isPreparing || state.isRefreshing ? "checking" : state.freshness;
  const refreshComparisonRef = useRef(controller.refresh);
  useEffect(() => {
    refreshComparisonRef.current = controller.refresh;
  }, [controller.refresh]);
  const handleTopbarRefresh = useCallback(() => {
    refreshComparisonRef.current();
  }, []);

  useEffect(() => {
    if (onTopbarComparisonChange === undefined) return;
    if (selectedTargetName === null || selectedTargetFullName === null) {
      onTopbarComparisonChange(null);
      return;
    }
    onTopbarComparisonChange({
      sourceLabel: setupSourceLabel,
      targetLabel: selectedTargetName,
      fullTargetRef: selectedTargetFullName,
      freshness: topbarFreshness,
      onRefresh: handleTopbarRefresh,
    });
  }, [
    onTopbarComparisonChange,
    selectedTargetName,
    selectedTargetFullName,
    setupSourceLabel,
    topbarFreshness,
    handleTopbarRefresh,
  ]);

  const startBlockedReason: AnalysisStartBlockedReason | null = !providerReady
    ? "providerNotConfigured"
    : preparedComparison === null ||
        state.selectedSource?.fullName !==
          preparedComparison.source?.fullName ||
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
            comboboxRef.current?.focusInput({ expand: false });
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
            comboboxRef.current?.focusInput({ expand: false });
            controller.refreshRemote();
          }}
        >
          Retry refresh
        </button>
      ) : null}
    </ActionAlert>
  ) : null;

  async function startAnalysis(): Promise<void> {
    if (preparedComparison === null || startingAnalysis || !providerReady)
      return;
    const trimmed = changeContext.trim();
    const outcome = await onStartAnalysis({
      target: preparedComparison.target.fullName,
      ...(preparedComparison.source === undefined
        ? {}
        : { source: preparedComparison.source.fullName }),
      freshnessToken: preparedComparison.freshnessToken,
      changeContext: trimmed.length > 0 ? trimmed : null,
    });
    if (outcome === "stale") controller.refresh();
  }

  return (
    <section
      className="repository-workspace"
      aria-labelledby="repository-workspace-heading"
    >
      <div className="setup-hero">
        <span className="brand-mark setup-hero-mark" aria-hidden="true">
          <Icon name="logo" />
        </span>
        <p className="setup-hero-wordmark">
          Change<span>Lens</span>
        </p>
        <p className="setup-hero-tagline">
          Evidence-backed review of what your branch changes.
        </p>
      </div>

      <header className="setup-page-header">
        <div className="setup-page-heading">
          <p className="eyebrow">Comparison setup</p>
          <h2 id="repository-workspace-heading">Analyze branch</h2>
        </div>
        <code className="setup-repo-path" title={repository.canonicalPath}>
          {repository.canonicalPath}
        </code>
      </header>

      <section
        className="setup-action-strip"
        aria-label="Comparison target and start"
      >
        {providerRow}
        <div className="setup-action-row">
          <div className="setup-branch-selector">
            <TargetCombobox
              label="Source branch"
              inputName="comparisonSource"
              currentBranchName={null}
              checkedOutFullNames={checkedOutFullNames}
              targets={sourceOptions}
              selectedTarget={selectedSource}
              query={sourceDiscovery.query}
              nextCursor={sourceDiscovery.nextCursor}
              unsupportedTargetCount={sourceDiscovery.unsupportedTargetCount}
              isDiscovering={sourceDiscovery.isDiscovering}
              discoveryFailed={sourceDiscovery.discoveryFailed}
              onQueryChange={sourceDiscovery.setQuery}
              onSelect={controller.selectSource}
              onLoadMore={sourceDiscovery.loadMore}
              onRetryDiscovery={sourceDiscovery.retry}
            />
            <span className="setup-branch-arrow" aria-hidden="true">
              →
            </span>
            <TargetCombobox
              comboboxRef={comboboxRef}
              label="Baseline branch"
              currentBranchName={currentBranchName}
              targets={baselineOptions}
              selectedTarget={state.selectedTarget}
              query={state.query}
              nextCursor={state.nextCursor}
              unsupportedTargetCount={state.unsupportedTargetCount}
              isDiscovering={state.isDiscovering}
              discoveryFailed={discoveryFailed}
              onQueryChange={controller.setQuery}
              onSelect={controller.selectTarget}
              onLoadMore={controller.loadMore}
            />
          </div>

          <button
            className="primary-button setup-start-button"
            type="button"
            data-starting={startingAnalysis}
            disabled={startBlockedReason !== null}
            aria-disabled={startingAnalysis}
            onClick={() => void startAnalysis()}
          >
            <Icon name={startingAnalysis ? "refresh" : "play"} />
            {startingAnalysis ? "Starting…" : "Start analysis"}
          </button>
        </div>

        {providerNotice}

        <div className="setup-status-bar">
          <ComparisonSummary
            preparedComparison={preparedComparison}
            freshness={state.freshness}
            preparationFailedTarget={
              state.errorSource === "preparation"
                ? (state.selectedTarget?.name ?? null)
                : null
            }
            blockedReason={startBlockedReason}
            isPreparing={state.isPreparing}
            isRefreshing={
              state.isRefreshing && state.remoteBaseline !== "refreshing"
            }
          />
          <FreshnessControl
            freshness={state.freshness}
            hasTarget={state.selectedTarget !== null}
            isBusy={state.isPreparing || state.isRefreshing}
            onRefresh={controller.refresh}
          />
        </div>
      </section>

      {state.remoteBaselineRef !== null ? (
        <RemoteBaselineBanner
          name={shortenTargetRef(state.remoteBaselineRef)}
          status={state.remoteBaseline}
          onRefresh={controller.refreshRemote}
          onCancel={controller.cancelRemoteBaselineRefresh}
        />
      ) : null}

      {preparedComparison !== null ? (
        <UncommittedExclusionStrip comparison={preparedComparison} />
      ) : null}

      {comparisonAlert}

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
        value={changeContext}
        disabled={startingAnalysis}
        onChange={setChangeContext}
      />

      {lastAnalysis !== null ? (
        <LastAnalysisLink
          result={lastAnalysis}
          disabled={startingAnalysis}
          onOpen={onOpenLastAnalysis}
        />
      ) : null}

      {preparedComparison !== null ? (
        <SetupTechnicalDetails comparison={preparedComparison} />
      ) : null}
    </section>
  );
}

function describeCheckedOutSource(head: RepositoryHead): ComparisonTarget {
  return head.kind === "branch"
    ? {
        kind: "local",
        name: head.name,
        fullName: `refs/heads/${head.name}`,
        revision: head.revision,
      }
    : {
        kind: "local",
        name: "HEAD (detached)",
        fullName: "HEAD",
        revision: head.revision,
      };
}
