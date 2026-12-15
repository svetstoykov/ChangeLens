import {
  useCallback,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from "react";
import { ActionError } from "./Actions/Models/ActionError";
import { normalizeActionError } from "./Actions/Services/normalizeActionError";
import { isLocalStateError } from "./Actions/Services/isLocalStateError";
import { presentActionError } from "./Actions/Services/presentActionError";
import { AnalysisProgressView } from "./Analysis/Components/AnalysisProgressView";
import { analysisErrorCodes } from "./Analysis/Constants/analysisErrorCodes";
import { describeAnalysisFailureCode } from "./Analysis/Services/describeAnalysisFailureCode";
import { useAnalysisRun } from "./Analysis/Hooks/useAnalysisRun";
import type { AnalysisClient } from "./Analysis/Interfaces/AnalysisClient";
import type { AnalysisRunSummary } from "./Analysis/Models/AnalysisRunSummary";
import type { AnalysisStartOutcome } from "./Analysis/Models/AnalysisStartOutcome";
import type { AnalysisStartRequest } from "./Analysis/Models/AnalysisStartRequest";
import { shortenTargetRef } from "./Analysis/Components/shortenTargetRef";
import {
  AppShell,
  type TopbarComparison,
  type TopbarRepository,
} from "./AppShell";
import { RepositoryWorkspace } from "./Comparisons/Components/RepositoryWorkspace";
import type { ComparisonClient } from "./Comparisons/Interfaces/ComparisonClient";
import type { LastAnalysisResult } from "./Comparisons/Models/LastAnalysisResult";
import type { EngineStatusClient } from "./EngineStatus/Interfaces/EngineStatusClient";
import { ReviewWorkspace } from "./ReviewWorkspace/Components/ReviewWorkspace";
import { ProviderSetupSection } from "./ProviderSettings/Components/ProviderSetupSection";
import { useProviderSettings } from "./ProviderSettings/Hooks/useProviderSettings";
import type { ProviderSettingsClient } from "./ProviderSettings/Interfaces/ProviderSettingsClient";
import { providerSettingsErrorCodes } from "./ProviderSettings/Constants/providerSettingsErrorCodes";
import { describeProviderDataNotice } from "./ProviderSettings/Services/describeProviderDataNotice";
import { RemoveRepositoryDialog } from "./Repositories/Components/RemoveRepositoryDialog";
import { RepositoriesDestination } from "./Repositories/Components/RepositoriesDestination";
import { RepositoryPickerDialog } from "./Repositories/Components/RepositoryPickerDialog";
import { repositoryErrorTitles } from "./Repositories/Constants/repositoryErrorTitles";
import { useRepositoryHistory } from "./Repositories/Hooks/useRepositoryHistory";
import type { RepositoryClient } from "./Repositories/Interfaces/RepositoryClient";
import type { RepositoryFolderPicker } from "./Repositories/Interfaces/RepositoryFolderPicker";
import type { RepositoryHistoryClient } from "./Repositories/Interfaces/RepositoryHistoryClient";
import type { OpenedRepository } from "./Repositories/Models/OpenedRepository";
import type { RecentRepository } from "./Repositories/Models/RecentRepository";
import type { RepositoryDescriptor } from "./Repositories/Models/RepositoryDescriptor";
import { HistoryDestination } from "./History/Components/HistoryDestination";
import { StartupFailure } from "./StartupFailure";
import { StartupProgress } from "./StartupProgress";
import { Icon } from "./Visuals/Components/Icon";
import type { ColorThemePreferenceClient } from "./Visuals/Interfaces/ColorThemePreferenceClient";
import { useColorTheme } from "./Visuals/Hooks/useColorTheme";
import "./styles.css";

interface AppProps {
  readonly engineStatusClient: EngineStatusClient;
  readonly repositoryClient: RepositoryClient;
  readonly repositoryHistoryClient: RepositoryHistoryClient;
  readonly repositoryFolderPicker: RepositoryFolderPicker;
  readonly colorThemePreferenceClient: ColorThemePreferenceClient;
  readonly analysisClient: AnalysisClient;
  readonly comparisonClient: ComparisonClient;
  readonly providerSettingsClient: ProviderSettingsClient;
}

type Workspace = OpenedRepository & {
  readonly generation: number;
  readonly preferredSource: string | null;
};

interface RetainedAnalysisRun {
  readonly runId: string;
  readonly attached: boolean;
  readonly terminal: boolean;
}

export type ApplicationState =
  | { readonly status: "checkingEngine" }
  | { readonly status: "loadingLocalState" }
  | { readonly status: "restoringRepository" }
  | { readonly status: "localStateError"; readonly error: ActionError }
  | { readonly status: "engineError"; readonly error: ActionError }
  | {
      readonly status: "selectingRepository";
      readonly recoveryError?: ActionError;
    }
  | { readonly status: "repositoryOpen"; readonly workspace: Workspace }
  | {
      readonly status: "replacingRepository";
      readonly workspace: Workspace;
      readonly activeRun: RetainedAnalysisRun | null;
    }
  | {
      readonly status: "repositoryHistory";
      readonly workspace: Workspace | null;
      readonly activeRun: RetainedAnalysisRun | null;
    }
  | {
      readonly status: "analysisHistory";
      readonly workspace: Workspace;
      readonly activeRun: RetainedAnalysisRun | null;
    }
  | {
      readonly status: "analysisRun";
      readonly workspace: Workspace;
      readonly runId: string;
      readonly attached: boolean;
    };

export function App({
  engineStatusClient,
  repositoryClient,
  repositoryHistoryClient,
  repositoryFolderPicker,
  colorThemePreferenceClient,
  analysisClient,
  comparisonClient,
  providerSettingsClient,
}: AppProps) {
  const [state, setState] = useState<ApplicationState>({
    status: "checkingEngine",
  });
  const [busyRepositoryId, setBusyRepositoryId] = useState<string | null>(null);
  const [pendingRemoval, setPendingRemoval] = useState<RecentRepository | null>(
    null,
  );
  const [retryGeneration, setRetryGeneration] = useState(0);
  const [retainedAnalysisRuns, setRetainedAnalysisRuns] = useState<
    ReadonlyMap<string, RetainedAnalysisRun>
  >(new Map());
  const [lastAnalyses, setLastAnalyses] = useState<
    ReadonlyMap<string, LastAnalysisResult>
  >(new Map());
  const [analysisError, setAnalysisError] = useState<ActionError | null>(null);
  const [setupComparison, setSetupComparison] =
    useState<TopbarComparison | null>(null);
  const [providerAnnouncement, setProviderAnnouncement] = useState<
    string | null
  >(null);
  const providerSettings = useProviderSettings(providerSettingsClient);
  const { reload: reloadProviderSettings } = providerSettings;
  const providerProfile =
    providerSettings.state.status === "configured"
      ? providerSettings.state.profile
      : null;
  const providerDataNotice =
    providerProfile === null ? null : (
      <p className="provider-data-notice">
        <Icon name="shield" />
        <span>{describeProviderDataNotice(providerProfile)}</span>
      </p>
    );
  const providerEditingBlocked =
    busyRepositoryId !== null ||
    [...retainedAnalysisRuns.values()].some((run) => !run.terminal);

  const handleSetupComparisonChange = useCallback(
    (next: TopbarComparison | null) => {
      setSetupComparison((current) => {
        if (current === next) return current;
        if (
          current !== null &&
          next !== null &&
          current.sourceLabel === next.sourceLabel &&
          current.targetLabel === next.targetLabel &&
          current.fullTargetRef === next.fullTargetRef &&
          current.freshness === next.freshness &&
          current.onRefresh === next.onRefresh
        ) {
          return current;
        }
        return next;
      });
    },
    [],
  );

  const displayedRun: RetainedAnalysisRun | null =
    state.status === "analysisRun"
      ? { runId: state.runId, attached: state.attached, terminal: false }
      : state.status === "replacingRepository" ||
          state.status === "repositoryHistory" ||
          state.status === "analysisHistory"
        ? state.activeRun
        : null;
  const displayedRunId = displayedRun?.runId ?? null;
  const displayedRunAttached = displayedRun?.attached ?? false;

  const activeDisplayedRunIdRef = useRef<string | null>(null);
  const openEpochRef = useRef(0);
  const lastChangeContextRef = useRef<Map<string, string | null>>(new Map());
  const repositoriesHeadingRef = useRef<HTMLHeadingElement>(null);
  const historyHeadingRef = useRef<HTMLHeadingElement>(null);

  const markRunTerminal = useCallback((runId: string): void => {
    setRetainedAnalysisRuns((current) => {
      let changed = false;
      const next = new Map(current);
      for (const [repositoryId, run] of next) {
        if (run.runId === runId && !run.terminal) {
          next.set(repositoryId, { ...run, terminal: true });
          changed = true;
        }
      }
      return changed ? next : current;
    });
  }, []);

  useEffect(() => {
    activeDisplayedRunIdRef.current = displayedRunId;
  }, [displayedRunId]);

  const analysisRun = useAnalysisRun(
    analysisClient,
    displayedRunId,
    markRunTerminal,
  );

  useEffect(() => {
    const pendingRunIds = [...retainedAnalysisRuns.values()]
      .filter((run) => !run.terminal && run.runId !== displayedRunId)
      .map((run) => run.runId);
    if (pendingRunIds.length === 0) return;

    let isActive = true;
    let isPolling = false;

    const pollPendingRuns = async (): Promise<void> => {
      if (!isActive || isPolling) return;
      isPolling = true;
      try {
        for (const runId of pendingRunIds) {
          if (!isActive) return;
          try {
            const summary = await analysisClient.pollRun(runId);
            if (!isActive) return;
            if (summary.terminal !== null || summary.state === "interrupted") {
              markRunTerminal(runId);
            }
          } catch (reason: unknown) {
            if (!isActive) return;
            if (isUnknownRunError(reason)) {
              markRunTerminal(runId);
            }
          }
        }
      } finally {
        isPolling = false;
      }
    };

    void pollPendingRuns();
    const timerId = window.setInterval(() => void pollPendingRuns(), 2_000);
    return () => {
      isActive = false;
      window.clearInterval(timerId);
    };
  }, [analysisClient, displayedRunId, markRunTerminal, retainedAnalysisRuns]);

  const runSummary = analysisRun.summary;
  const reviewSummary =
    analysisRun.error === null &&
    runSummary !== null &&
    (runSummary.state === "completed" ||
      runSummary.state === "completedWithLimitations")
      ? runSummary
      : null;
  const reviewModel = reviewSummary?.readingModel ?? null;
  const theme = useColorTheme(colorThemePreferenceClient);
  const { applyStoredTheme } = theme;
  const { history, historyError, setHistory, setHistoryError, refreshHistory } =
    useRepositoryHistory(repositoryHistoryClient, (error) =>
      setState({ status: "localStateError", error }),
    );

  const loadLastAnalysis = useCallback(
    async (repositoryId: string, canonicalPath: string): Promise<void> => {
      const last = await readLastAnalysis(analysisClient, canonicalPath);
      if (last === null) return;
      setLastAnalyses((current) => {
        const existing = current.get(repositoryId);
        if (
          existing !== undefined &&
          existing.completedAt >= last.completedAt
        ) {
          return current;
        }
        return new Map(current).set(repositoryId, last);
      });
    },
    [analysisClient],
  );

  useEffect(() => {
    let isCurrent = true;
    openEpochRef.current += 1;

    async function start(): Promise<void> {
      try {
        await engineStatusClient.checkStatus();
        if (!isCurrent) return;
        await reloadProviderSettings();
        if (!isCurrent) return;
        setState({ status: "loadingLocalState" });

        const [storedTheme, recent] = await Promise.all([
          colorThemePreferenceClient.getColorTheme(),
          repositoryHistoryClient.listRecentRepositories(),
        ]);
        if (!isCurrent) return;
        applyStoredTheme(storedTheme);
        setHistory(recent);

        const activeRuns = await readActiveRunIds(
          analysisClient,
          recent.repositories,
        );
        if (!isCurrent) return;
        if (activeRuns.length > 0) {
          setRetainedAnalysisRuns((current) => {
            const next = new Map(current);
            for (const activeRun of activeRuns) {
              next.set(activeRun.repositoryId, {
                runId: activeRun.runId,
                attached: true,
                terminal: false,
              });
            }
            return next;
          });
        }

        setState({ status: "restoringRepository" });

        try {
          const restoration =
            await repositoryHistoryClient.restoreLastRepository();
          if (!isCurrent) return;
          if (restoration.state === "none") {
            setState({ status: "selectingRepository" });
            return;
          }

          const workspace: Workspace = {
            repositoryId: restoration.repositoryId,
            repository: restoration.repository,
            preferredTarget: restoration.preferredTarget,
            preferredSource: null,
            generation: 1,
          };
          const activeRunId = await readActiveRunId(
            analysisClient,
            restoration.repository.canonicalPath,
          );
          if (!isCurrent) return;
          if (activeRunId === null) {
            setState({ status: "repositoryOpen", workspace });
            void loadLastAnalysis(
              restoration.repositoryId,
              restoration.repository.canonicalPath,
            );
            return;
          }

          setRetainedAnalysisRuns((current) =>
            new Map(current).set(restoration.repositoryId, {
              runId: activeRunId,
              attached: true,
              terminal: false,
            }),
          );
          setState({
            status: "analysisRun",
            workspace,
            runId: activeRunId,
            attached: true,
          });
        } catch (reason: unknown) {
          if (!isCurrent) return;
          const error = normalizeActionError(reason);
          setState(
            isLocalStateError(error)
              ? { status: "localStateError", error }
              : { status: "selectingRepository", recoveryError: error },
          );
        }
      } catch (reason: unknown) {
        if (!isCurrent) return;
        const error = normalizeActionError(reason);
        setState(
          isLocalStateError(error)
            ? { status: "localStateError", error }
            : { status: "engineError", error },
        );
      }
    }

    void start();
    return () => {
      isCurrent = false;
    };
  }, [
    analysisClient,
    applyStoredTheme,
    colorThemePreferenceClient,
    engineStatusClient,
    loadLastAnalysis,
    reloadProviderSettings,
    repositoryHistoryClient,
    retryGeneration,
    setHistory,
  ]);

  function commitRepository(
    opened: OpenedRepository,
    preferredSource: string | null = null,
  ) {
    setAnalysisError(null);
    setSetupComparison(null);
    setState((current) => ({
      status: "repositoryOpen",
      workspace: nextWorkspace(current, opened, preferredSource),
    }));
    void refreshHistory();
    void loadLastAnalysis(opened.repositoryId, opened.repository.canonicalPath);
  }

  function attachToAnalysisRun(
    opened: OpenedRepository,
    run: RetainedAnalysisRun,
  ) {
    setAnalysisError(null);
    setRetainedAnalysisRuns((current) =>
      new Map(current).set(opened.repositoryId, run),
    );
    setState((current) => ({
      status: "analysisRun",
      workspace: attachmentWorkspace(current, opened),
      runId: run.runId,
      attached: run.attached,
    }));
    void refreshHistory();
  }

  function markDisplayedRunTerminal(): void {
    const summary = analysisRun.summary;
    if (displayedRunId === null || summary === null) return;
    if (summary.terminal === null && summary.state !== "interrupted") return;
    markRunTerminal(displayedRunId);
  }

  async function openOrAttachToRepository(
    opened: OpenedRepository,
    openEpoch: number,
  ): Promise<void> {
    if (openEpoch !== openEpochRef.current) {
      return;
    }

    const retainedForRepository = retainedAnalysisRuns.get(opened.repositoryId);
    if (retainedForRepository !== undefined) {
      attachToAnalysisRun(opened, retainedForRepository);
      return;
    }

    const activeRunId = await readActiveRunId(
      analysisClient,
      opened.repository.canonicalPath,
    );
    if (openEpoch !== openEpochRef.current) {
      return;
    }

    if (activeRunId !== null) {
      attachToAnalysisRun(opened, {
        runId: activeRunId,
        attached: true,
        terminal: false,
      });
      return;
    }

    commitRepository(opened);
  }

  async function openRepositoryFromPicker(
    opened: OpenedRepository,
    source: "selecting" | "replacing",
  ): Promise<void> {
    markDisplayedRunTerminal();
    const openEpoch = ++openEpochRef.current;
    try {
      await openOrAttachToRepository(opened, openEpoch);
    } catch (reason: unknown) {
      if (openEpoch !== openEpochRef.current) {
        return;
      }
      const error = normalizeActionError(reason);
      if (isLocalStateError(error)) {
        setState({ status: "localStateError", error });
      } else if (source === "selecting") {
        setState({ status: "selectingRepository", recoveryError: error });
      } else {
        commitRepository(opened);
        setAnalysisError(error);
      }
    }
  }

  const handleRepositoryRefreshed = useCallback(
    (repository: RepositoryDescriptor) => {
      setState((current) => {
        if (
          current.status !== "repositoryOpen" &&
          current.status !== "replacingRepository" &&
          current.status !== "repositoryHistory" &&
          current.status !== "analysisHistory"
        ) {
          return current;
        }
        if (
          current.workspace === null ||
          current.workspace.repository.canonicalPath !==
            repository.canonicalPath
        ) {
          return current;
        }
        return { ...current, workspace: { ...current.workspace, repository } };
      });
    },
    [],
  );

  async function openRecent(repository: RecentRepository): Promise<void> {
    if (busyRepositoryId !== null) return;
    markDisplayedRunTerminal();
    const openEpoch = ++openEpochRef.current;
    setBusyRepositoryId(repository.repositoryId);
    setHistoryError(null);
    try {
      const opened = await repositoryClient.openRepository(
        repository.canonicalPath,
      );
      await openOrAttachToRepository(opened, openEpoch);
    } catch (reason: unknown) {
      const error = normalizeActionError(reason);
      if (isLocalStateError(error)) {
        setState({ status: "localStateError", error });
      } else {
        setHistoryError(error);
      }
    } finally {
      setBusyRepositoryId(null);
    }
  }

  async function confirmRemoveRecent(): Promise<void> {
    if (pendingRemoval === null || busyRepositoryId !== null) return;
    const repository = pendingRemoval;
    setBusyRepositoryId(repository.repositoryId);
    setHistoryError(null);
    try {
      await repositoryHistoryClient.removeRecentRepository(
        repository.repositoryId,
      );
      setPendingRemoval(null);
      await refreshHistory();
    } catch (reason: unknown) {
      setPendingRemoval(null);
      const error = normalizeActionError(reason);
      if (isLocalStateError(error)) {
        setState({ status: "localStateError", error });
      } else {
        setHistoryError(error);
      }
    } finally {
      setBusyRepositoryId(null);
    }
  }

  function forgetLastAnalysis(repositoryId: string): void {
    setLastAnalyses((current) => {
      const next = new Map(current);
      next.delete(repositoryId);
      return next;
    });
  }

  async function startPreparedAnalysis(
    workspace: Workspace,
    request: AnalysisStartRequest,
    providerRevision: string,
    isStale: () => boolean = () => false,
  ): Promise<AnalysisStartOutcome> {
    const result = await analysisClient.start(
      workspace.repository.canonicalPath,
      request.target,
      request.source,
      request.freshnessToken,
      request.changeContext,
      providerRevision,
    );
    if (isStale()) return "unavailable";
    if (result.state === "rejectedStale") return "stale";
    if (result.state === "accepted") {
      forgetLastAnalysis(workspace.repositoryId);
      attachToAnalysisRun(workspace, {
        runId: result.runId,
        attached: false,
        terminal: false,
      });
      return "accepted";
    }

    const existingRun = await readRunSummary(
      analysisClient,
      result.activeRunId,
    );
    if (isStale()) return "unavailable";
    if (
      existingRun === null ||
      existingRun.repository.repositoryId !== workspace.repositoryId
    ) {
      setAnalysisError(
        new ActionError("operation", [
          {
            type: "Conflict",
            code: analysisErrorCodes.activeRunUnavailable,
            message:
              "An analysis run is already active for this repository, but ChangeLens could not read it. Try again in a moment.",
          },
        ]),
      );
      return "unavailable";
    }

    forgetLastAnalysis(workspace.repositoryId);
    attachToAnalysisRun(workspace, {
      runId: existingRun.runId,
      attached: true,
      terminal: false,
    });
    return "attached";
  }

  function providerStartFailure(): ActionError | null {
    const settings = providerSettings.state;
    if (settings.status === "configured") return null;

    if (settings.status === "loading") {
      return new ActionError("operation", [
        {
          type: "InvalidOperation",
          code: providerSettingsErrorCodes.notConfigured,
          message:
            "Provider settings are still loading. Wait a moment, then start the analysis again.",
        },
      ]);
    }

    const code =
      settings.status === "absent"
        ? providerSettingsErrorCodes.notConfigured
        : settings.status === "unreadable"
          ? providerSettingsErrorCodes.unreadable
          : providerSettingsErrorCodes.storageFailed;
    const copy = describeAnalysisFailureCode(code);
    return new ActionError("operation", [
      {
        type: "InvalidOperation",
        code,
        message: `${copy.summary} ${copy.nextStep}`,
      },
    ]);
  }

  function handleProviderStartFailure(error: ActionError): boolean {
    const code = error.errors[0]?.code;
    if (
      code !== providerSettingsErrorCodes.notConfigured &&
      code !== providerSettingsErrorCodes.unreadable &&
      code !== providerSettingsErrorCodes.storageFailed &&
      code !== providerSettingsErrorCodes.staleRevision
    ) {
      return false;
    }
    const copy = describeAnalysisFailureCode(code);
    setAnalysisError(
      new ActionError("operation", [
        {
          type:
            code === providerSettingsErrorCodes.notConfigured
              ? "InvalidOperation"
              : "Conflict",
          code,
          message: `${copy.summary} ${copy.nextStep}`,
        },
      ]),
    );
    void providerSettings.reload();
    return true;
  }

  async function startAnalysis(
    workspace: Workspace,
    request: AnalysisStartRequest,
  ): Promise<AnalysisStartOutcome> {
    if (busyRepositoryId !== null) {
      setAnalysisError(
        new ActionError("operation", [
          {
            type: "Conflict",
            code: analysisErrorCodes.startInProgress,
            message:
              "Another action is still running for this repository. Wait for it to finish, then start the analysis again.",
          },
        ]),
      );
      return "unavailable";
    }

    const providerFailure = providerStartFailure();
    if (
      providerFailure !== null ||
      providerSettings.state.status !== "configured"
    ) {
      if (providerFailure !== null) {
        setAnalysisError(providerFailure);
      }
      return "unavailable";
    }
    const providerRevision = providerSettings.state.profile.revision;

    lastChangeContextRef.current.set(
      workspace.repositoryId,
      request.changeContext,
    );
    setAnalysisError(null);
    setBusyRepositoryId(workspace.repositoryId);
    try {
      return await startPreparedAnalysis(workspace, request, providerRevision);
    } catch (reason: unknown) {
      const error = normalizeActionError(reason);
      if (handleProviderStartFailure(error)) {
        return "unavailable";
      }
      if (isLocalStateError(error)) {
        setState({ status: "localStateError", error });
      } else {
        setAnalysisError(error);
      }
      return "unavailable";
    } finally {
      setBusyRepositoryId(null);
    }
  }

  async function retryAnalysisRun(
    workspace: Workspace,
    summary: AnalysisRunSummary,
  ): Promise<void> {
    if (busyRepositoryId !== null) {
      setAnalysisError(
        new ActionError("operation", [
          {
            type: "Conflict",
            code: analysisErrorCodes.startInProgress,
            message:
              "Another action is still running for this repository. Wait for it to finish, then retry the analysis.",
          },
        ]),
      );
      return;
    }

    const providerFailure = providerStartFailure();
    if (
      providerFailure !== null ||
      providerSettings.state.status !== "configured"
    ) {
      if (providerFailure !== null) {
        setAnalysisError(providerFailure);
      }
      return;
    }
    const providerRevision = providerSettings.state.profile.revision;

    const openEpoch = openEpochRef.current;
    setAnalysisError(null);
    setBusyRepositoryId(workspace.repositoryId);
    try {
      const prepared = await comparisonClient.prepare({
        path: workspace.repository.canonicalPath,
        target: summary.comparison.target,
        ...(summary.comparison.source === undefined
          ? {}
          : { source: summary.comparison.source }),
      });
      if (openEpoch !== openEpochRef.current) {
        return;
      }
      if (
        prepared.readiness.state === "conflicts" ||
        prepared.readiness.state === "empty" ||
        prepared.currentWorkCommitCount === 0
      ) {
        setAnalysisError(
          new ActionError("operation", [
            {
              type: "Conflict",
              code: analysisErrorCodes.retryUnavailable,
              message:
                prepared.readiness.state === "conflicts"
                  ? "The repository changed and now has unresolved conflicts, so this run cannot be retried directly. Return to repository setup to review the comparison."
                  : "The repository changed and no longer has committed changes for this target, so this run cannot be retried directly. Return to repository setup to choose a comparison.",
            },
          ]),
        );
        return;
      }

      const lastChangeContext =
        lastChangeContextRef.current.get(workspace.repositoryId) ?? null;
      const outcome = await startPreparedAnalysis(
        workspace,
        {
          target: summary.comparison.target,
          ...(summary.comparison.source === undefined
            ? {}
            : { source: summary.comparison.source }),
          freshnessToken: prepared.freshnessToken,
          changeContext: lastChangeContext,
        },
        providerRevision,
        () => openEpoch !== openEpochRef.current,
      );
      if (openEpoch !== openEpochRef.current) {
        return;
      }
      if (outcome === "stale") {
        setAnalysisError(
          new ActionError("operation", [
            {
              type: "Conflict",
              code: analysisErrorCodes.comparisonStale,
              message:
                "The repository changed before the retried run could start. Retry again or return to repository setup.",
            },
          ]),
        );
      }
    } catch (reason: unknown) {
      if (openEpoch !== openEpochRef.current) {
        return;
      }
      const error = normalizeActionError(reason);
      if (handleProviderStartFailure(error)) {
        return;
      }
      if (isLocalStateError(error)) {
        setState({ status: "localStateError", error });
      } else {
        setAnalysisError(error);
      }
    } finally {
      setBusyRepositoryId((current) =>
        current === workspace.repositoryId ? null : current,
      );
    }
  }

  function cancelAnalysisRun(runId: string): void {
    setAnalysisError(null);
    analysisClient.cancel(runId).catch((reason: unknown) => {
      if (activeDisplayedRunIdRef.current !== runId) {
        return;
      }
      const error = normalizeActionError(reason);
      if (isLocalStateError(error)) {
        setState({ status: "localStateError", error });
      } else {
        setAnalysisError(error);
      }
    });
  }

  async function returnToSetup(
    workspace: Workspace,
    comparison?: {
      readonly target: string;
      readonly source: string | null;
    },
  ): Promise<void> {
    openEpochRef.current += 1;
    setAnalysisError(null);
    if (
      reviewSummary !== null &&
      reviewModel !== null &&
      reviewSummary.runId === displayedRunId &&
      reviewSummary.repository.repositoryId === workspace.repositoryId &&
      reviewSummary.terminal !== null
    ) {
      const result: LastAnalysisResult = {
        runId: reviewSummary.runId,
        target: reviewSummary.comparison.target,
        completedAt: reviewSummary.terminal.terminalAt,
      };
      setLastAnalyses((current) =>
        new Map(current).set(workspace.repositoryId, result),
      );
    }
    setRetainedAnalysisRuns((current) => {
      const next = new Map(current);
      next.delete(workspace.repositoryId);
      return next;
    });
    setBusyRepositoryId(workspace.repositoryId);
    try {
      const opened = await repositoryClient.openRepository(
        workspace.repository.canonicalPath,
      );
      commitRepository(
        comparison === undefined
          ? opened
          : { ...opened, preferredTarget: comparison.target },
        comparison?.source ?? null,
      );
    } catch (reason: unknown) {
      const error = normalizeActionError(reason);
      setState(
        isLocalStateError(error)
          ? { status: "localStateError", error }
          : { status: "selectingRepository", recoveryError: error },
      );
    } finally {
      setBusyRepositoryId(null);
    }
  }

  function handleHistoryRunDeleted(runId: string, repository: Workspace): void {
    setRetainedAnalysisRuns((current) => {
      const next = new Map(current);
      for (const [repositoryId, run] of next) {
        if (run.runId === runId) {
          next.delete(repositoryId);
        }
      }
      return next;
    });
    setState((current) =>
      current.status === "analysisHistory" && current.activeRun?.runId === runId
        ? { ...current, activeRun: null }
        : current,
    );
    forgetLastAnalysis(repository.repositoryId);
    void loadLastAnalysis(
      repository.repositoryId,
      repository.repository.canonicalPath,
    );
  }

  function runAnalysisAgain(
    workspace: Workspace,
    summary: AnalysisRunSummary,
  ): void {
    void returnToSetup(workspace, {
      target: summary.comparison.target,
      source: summary.comparison.source ?? null,
    });
  }

  const shellThemeProps = {
    colorTheme: theme.colorTheme,
    onToggleColorTheme: () => void theme.toggleColorTheme(),
    themeError: theme.themeError,
    onDismissThemeError: theme.dismissThemeError,
  };

  function providerSetupSection(layout: "entry" | "setup") {
    return (
      <ProviderSetupSection
        client={providerSettingsClient}
        controller={providerSettings}
        editingBlocked={providerEditingBlocked}
        announcement={providerAnnouncement}
        onAnnouncementChange={setProviderAnnouncement}
        layout={layout}
      />
    );
  }

  if (
    state.status === "checkingEngine" ||
    state.status === "loadingLocalState" ||
    state.status === "restoringRepository"
  ) {
    return (
      <AppShell {...shellThemeProps}>
        <StartupProgress stage={state.status} />
      </AppShell>
    );
  }

  if (state.status === "engineError" || state.status === "localStateError") {
    return (
      <AppShell {...shellThemeProps}>
        <StartupFailure
          error={state.error}
          localStateUnavailable={state.status === "localStateError"}
          focusRetry={retryGeneration > 0}
          onRetry={() => {
            setState({ status: "checkingEngine" });
            setRetryGeneration((generation) => generation + 1);
          }}
        />
      </AppShell>
    );
  }

  if (state.status === "selectingRepository") {
    const recovery = state.recoveryError
      ? presentActionError(state.recoveryError, repositoryErrorTitles)
      : null;
    return (
      <AppShell
        {...shellThemeProps}
        showRepositoryNavigation
        currentDestination="change"
        onShowRepositories={() => {
          openEpochRef.current += 1;
          setState({
            status: "repositoryHistory",
            workspace: null,
            activeRun: null,
          });
          void refreshHistory();
        }}
      >
        {recovery ? (
          <section className="startup-recovery" role="alert">
            <strong>{recovery.title}</strong>
            <p>{recovery.entries.map((entry) => entry.message).join(" ")}</p>
          </section>
        ) : null}
        {providerSetupSection("entry")}
        <RepositoryPickerDialog
          dismissible={false}
          onDismiss={() => undefined}
          selectFolder={() => repositoryFolderPicker.selectFolder()}
          onOpenRepository={(path) => repositoryClient.openRepository(path)}
          onRepositoryOpened={(opened) =>
            void openRepositoryFromPicker(opened, "selecting")
          }
        />
      </AppShell>
    );
  }

  const workspace = state.workspace;
  const replacing = state.status === "replacingRepository";
  const showingHistory = state.status === "repositoryHistory";
  const showingAnalysisHistory = state.status === "analysisHistory";
  const isReviewActive =
    workspace !== null &&
    displayedRunId !== null &&
    reviewModel !== null &&
    reviewSummary !== null &&
    !showingHistory &&
    !showingAnalysisHistory;
  const isProgressActive =
    workspace !== null &&
    displayedRunId !== null &&
    !isReviewActive &&
    !showingHistory &&
    !showingAnalysisHistory;
  const isProgressTerminal =
    analysisRun.error !== null ||
    analysisRun.summary?.terminal !== null ||
    analysisRun.summary?.state === "interrupted";

  const displayedRunSource =
    displayedRunId !== null && analysisRun.summary !== null
      ? (analysisRun.summary.comparison.source ?? null)
      : null;
  const topbarRepository: TopbarRepository | null =
    workspace === null
      ? null
      : {
          name: workspace.repository.name,
          canonicalPath: workspace.repository.canonicalPath,
          headLabel:
            displayedRunSource !== null
              ? shortenTargetRef(displayedRunSource)
              : workspace.repository.head.kind === "branch"
                ? workspace.repository.head.name
                : "Detached HEAD",
          isDetached:
            displayedRunSource === null &&
            workspace.repository.head.kind !== "branch",
        };
  const analyzedCommitNotCheckedOut =
    analysisRun.summary !== null &&
    analysisRun.summary.repository.head !== workspace?.repository.head.revision;

  let topbarComparison: TopbarComparison | null = null;
  if (workspace !== null) {
    if (displayedRunId !== null && analysisRun.summary !== null) {
      topbarComparison = {
        targetLabel: shortenTargetRef(analysisRun.summary.comparison.target),
        fullTargetRef: analysisRun.summary.comparison.target,
      };
    } else if (displayedRunId === null) {
      topbarComparison =
        setupComparison ??
        (workspace.preferredTarget !== null
          ? {
              targetLabel: shortenTargetRef(workspace.preferredTarget),
              fullTargetRef: workspace.preferredTarget,
            }
          : null);
    }
  }

  let topbarBack: ReactNode = null;
  if (isReviewActive && workspace !== null) {
    topbarBack = (
      <button
        className="secondary-button topbar-action-button"
        type="button"
        title="Back to comparison setup"
        onClick={() => void returnToSetup(workspace)}
      >
        <Icon name="arrowLeft" />
        Setup
      </button>
    );
  }

  let topbarActions: ReactNode = null;
  if (
    isProgressActive &&
    !isProgressTerminal &&
    workspace !== null &&
    analysisRun.summary !== null &&
    displayedRunId !== null
  ) {
    topbarActions = (
      <button
        className="secondary-button topbar-action-button"
        type="button"
        disabled={analysisRun.summary.cancellationRequested}
        onClick={() => cancelAnalysisRun(displayedRunId)}
      >
        <Icon name="xCircle" />
        {analysisRun.summary.cancellationRequested
          ? "Cancelling…"
          : "Cancel analysis"}
      </button>
    );
  }

  return (
    <AppShell
      {...shellThemeProps}
      hasRepository={workspace !== null}
      repository={topbarRepository}
      comparison={topbarComparison}
      topbarBack={topbarBack}
      topbarActions={topbarActions}
      fullBleedMain={isReviewActive}
      showRepositoryNavigation
      currentDestination={
        showingHistory
          ? "repositories"
          : showingAnalysisHistory
            ? "history"
            : "change"
      }
      onShowRepositories={() => {
        markDisplayedRunTerminal();
        openEpochRef.current += 1;
        setState({
          status: "repositoryHistory",
          workspace,
          activeRun: displayedRun,
        });
        void refreshHistory();
      }}
      onShowHistory={() => {
        markDisplayedRunTerminal();
        openEpochRef.current += 1;
        if (!workspace) return;
        setState({
          status: "analysisHistory",
          workspace,
          activeRun: displayedRun,
        });
      }}
      onShowCurrentChange={() => {
        markDisplayedRunTerminal();
        openEpochRef.current += 1;
        if (!workspace) return;
        setState(
          displayedRun === null
            ? { status: "repositoryOpen", workspace }
            : {
                status: "analysisRun",
                workspace,
                runId: displayedRun.runId,
                attached: displayedRun.attached,
              },
        );
      }}
      onOpenAnotherRepository={() => {
        markDisplayedRunTerminal();
        openEpochRef.current += 1;
        if (workspace) {
          setState({
            status: "replacingRepository",
            workspace,
            activeRun: displayedRun,
          });
        }
      }}
    >
      {replacing && workspace ? (
        <RepositoryPickerDialog
          dismissible
          onDismiss={() => {
            openEpochRef.current += 1;
            setState(
              displayedRun === null
                ? { status: "repositoryOpen", workspace }
                : {
                    status: "analysisRun",
                    workspace,
                    runId: displayedRun.runId,
                    attached: displayedRun.attached,
                  },
            );
          }}
          selectFolder={() => repositoryFolderPicker.selectFolder()}
          onOpenRepository={(path) => repositoryClient.openRepository(path)}
          onRepositoryOpened={(opened) =>
            void openRepositoryFromPicker(opened, "replacing")
          }
        />
      ) : null}
      {pendingRemoval !== null ? (
        <RemoveRepositoryDialog
          repository={pendingRemoval}
          busy={busyRepositoryId === pendingRemoval.repositoryId}
          fallbackFocusRef={repositoriesHeadingRef}
          onConfirm={() => void confirmRemoveRecent()}
          onCancel={() => {
            if (busyRepositoryId === null) {
              setPendingRemoval(null);
            }
          }}
        />
      ) : null}
      {showingHistory ? (
        <RepositoriesDestination
          repositories={history.repositories}
          headingRef={repositoriesHeadingRef}
          currentRepositoryId={workspace?.repositoryId ?? null}
          error={historyError}
          busyRepositoryId={busyRepositoryId}
          onOpen={(repository) => void openRecent(repository)}
          onRemove={(repository) => setPendingRemoval(repository)}
          onChooseAnother={() => {
            openEpochRef.current += 1;
            if (workspace) {
              setState({
                status: "replacingRepository",
                workspace,
                activeRun: displayedRun,
              });
            } else {
              setState({ status: "selectingRepository" });
            }
          }}
        />
      ) : null}
      {showingAnalysisHistory && workspace ? (
        <HistoryDestination
          repository={workspace.repository}
          analysisClient={analysisClient}
          headingRef={historyHeadingRef}
          onOpenRun={(runId) => {
            if (busyRepositoryId !== null) return;
            attachToAnalysisRun(workspace, {
              runId,
              attached: false,
              terminal: true,
            });
          }}
          onRunDeleted={(runId) => handleHistoryRunDeleted(runId, workspace)}
        />
      ) : null}
      {workspace && displayedRunId !== null ? (
        <div
          className="review-workspace-host"
          hidden={showingHistory || showingAnalysisHistory}
        >
          {reviewModel !== null && reviewSummary !== null ? (
            <ReviewWorkspace
              key={reviewSummary.runId}
              analysisClient={analysisClient}
              comparisonClient={comparisonClient}
              summary={reviewSummary}
              model={reviewModel}
              analyzedCommitNotCheckedOut={analyzedCommitNotCheckedOut}
              actionError={analysisError}
              onDismissActionError={() => setAnalysisError(null)}
              onRunAnalysisAgain={() =>
                runAnalysisAgain(workspace, reviewSummary)
              }
            />
          ) : (
            <AnalysisProgressView
              summary={analysisRun.summary}
              error={analysisRun.error}
              actionError={analysisError}
              attached={displayedRunAttached}
              retrying={busyRepositoryId === workspace.repositoryId}
              onRetry={analysisRun.retry}
              onRetryRun={() => {
                if (analysisRun.summary !== null) {
                  void retryAnalysisRun(workspace, analysisRun.summary);
                }
              }}
              onDismissActionError={() => setAnalysisError(null)}
              onReturnToSetup={() => void returnToSetup(workspace)}
              providerNotice={providerDataNotice}
            />
          )}
        </div>
      ) : null}
      {workspace && displayedRunId === null ? (
        <div hidden={showingHistory || showingAnalysisHistory}>
          <RepositoryWorkspace
            key={workspace.generation}
            repository={workspace.repository}
            preferredTarget={workspace.preferredTarget}
            preferredSource={workspace.preferredSource}
            comparisonClient={comparisonClient}
            startingAnalysis={busyRepositoryId === workspace.repositoryId}
            analysisError={analysisError}
            lastAnalysis={lastAnalyses.get(workspace.repositoryId) ?? null}
            providerReady={providerProfile !== null}
            providerRow={providerSetupSection("setup")}
            providerNotice={providerDataNotice}
            onRepositoryRefreshed={handleRepositoryRefreshed}
            onTopbarComparisonChange={handleSetupComparisonChange}
            onStartAnalysis={(request) => startAnalysis(workspace, request)}
            onDismissAnalysisError={() => setAnalysisError(null)}
            onOpenLastAnalysis={(runId) => {
              if (busyRepositoryId !== null) return;
              attachToAnalysisRun(workspace, {
                runId,
                attached: false,
                terminal: true,
              });
            }}
          />
        </div>
      ) : null}
    </AppShell>
  );
}

function nextWorkspace(
  current: ApplicationState,
  opened: OpenedRepository,
  preferredSource: string | null = null,
): Workspace {
  const previousWorkspace = "workspace" in current ? current.workspace : null;
  return {
    ...opened,
    preferredSource,
    generation: (previousWorkspace?.generation ?? 0) + 1,
  };
}

function attachmentWorkspace(
  current: ApplicationState,
  opened: OpenedRepository,
): Workspace {
  const previousWorkspace = "workspace" in current ? current.workspace : null;
  return previousWorkspace !== null &&
    previousWorkspace.repositoryId === opened.repositoryId
    ? { ...previousWorkspace, ...opened }
    : nextWorkspace(current, opened);
}

async function readActiveRunId(
  analysisClient: AnalysisClient,
  canonicalPath: string,
): Promise<string | null> {
  const result = await analysisClient.getActive(canonicalPath);
  return result.state === "active" ? result.run.runId : null;
}

async function readActiveRunIds(
  analysisClient: AnalysisClient,
  repositories: readonly RecentRepository[],
): Promise<ReadonlyArray<{ repositoryId: string; runId: string }>> {
  const found = await Promise.all(
    repositories.map(async (repository) => {
      try {
        const runId = await readActiveRunId(
          analysisClient,
          repository.canonicalPath,
        );
        return runId === null
          ? null
          : { repositoryId: repository.repositoryId, runId };
      } catch {
        return null;
      }
    }),
  );
  return found.filter(
    (activeRun): activeRun is { repositoryId: string; runId: string } =>
      activeRun !== null,
  );
}

async function readLastAnalysis(
  analysisClient: AnalysisClient,
  canonicalPath: string,
): Promise<LastAnalysisResult | null> {
  try {
    const result = await analysisClient.getLast(canonicalPath);
    return result.state === "found"
      ? {
          runId: result.run.runId,
          target: result.run.target,
          completedAt: result.run.completedAt,
        }
      : null;
  } catch {
    return null;
  }
}

async function readRunSummary(
  analysisClient: AnalysisClient,
  runId: string,
): Promise<AnalysisRunSummary | null> {
  try {
    return await analysisClient.pollRun(runId);
  } catch {
    return null;
  }
}

function isUnknownRunError(reason: unknown): boolean {
  return (
    normalizeActionError(reason).errors[0]?.code ===
    analysisErrorCodes.unknownRun
  );
}
