import { useCallback, useEffect, useRef, useState } from "react";
import { ActionError } from "../../Actions/Models/ActionError";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { RepositoryDescriptor } from "../../Repositories/Models/RepositoryDescriptor";
import type { ComparisonClient } from "../Interfaces/ComparisonClient";
import type { ComparisonWorkspaceState } from "../Models/ComparisonWorkspaceState";
import type { ComparisonTarget } from "../Models/ComparisonTarget";
import { comparisonErrorCodes } from "../Constants/comparisonErrorCodes";
import { findExactTarget } from "../Services/findExactTarget";

interface UseComparisonControllerOptions {
  readonly repository: RepositoryDescriptor;
  readonly comparisonClient: ComparisonClient;
  readonly preferredTarget: string | null;
  readonly preferredSource: string | null;
  readonly onRepositoryRefreshed: (repository: RepositoryDescriptor) => void;
}

interface ComparisonController {
  readonly state: ComparisonWorkspaceState;
  readonly selectTarget: (target: ComparisonTarget) => void;
  readonly selectSource: (source: ComparisonTarget) => void;
  readonly setQuery: (query: string) => void;
  readonly loadMore: () => void;
  readonly refresh: () => void;
  readonly checkFreshness: () => void;
  readonly refreshRemote: () => void;
  readonly cancelRemoteBaselineRefresh: () => void;
  readonly resetSearch: () => void;
  readonly retryDiscovery: () => void;
  readonly retryPreparation: () => void;
}

const initialState: ComparisonWorkspaceState = {
  targets: [],
  selectedTarget: null,
  selectedSource: null,
  preparedComparison: null,
  freshness: "unknown",
  remoteBaseline: "idle",
  remoteBaselineRef: null,
  error: null,
  errorSource: null,
  query: "",
  nextCursor: null,
  targetSetToken: null,
  unsupportedTargetCount: 0,
  isDiscovering: false,
  isPreparing: false,
  isRefreshing: false,
};

export function useComparisonController({
  repository,
  comparisonClient,
  preferredTarget,
  preferredSource,
  onRepositoryRefreshed,
}: UseComparisonControllerOptions): ComparisonController {
  const [state, setState] = useState<ComparisonWorkspaceState>(initialState);
  const stateRef = useRef(state);
  const discoveryEpochRef = useRef(0);
  const preparationEpochRef = useRef(0);
  const freshnessEpochRef = useRef(0);
  const refreshEpochRef = useRef(0);
  const remoteBaselineEpochRef = useRef(0);
  const sourceFetchEpochRef = useRef(0);
  const pendingSourceFetchRef = useRef<{
    readonly source: ComparisonTarget;
    readonly epoch: number;
  } | null>(null);
  const pendingSourceTargetRef = useRef<ComparisonTarget | null>(null);
  const queryTimerRef = useRef<number | undefined>(undefined);
  const checkedOutSourceFullName =
    repository.head.kind === "branch"
      ? `refs/heads/${repository.head.name}`
      : "HEAD";

  const updateState = useCallback(
    (
      updater: (current: ComparisonWorkspaceState) => ComparisonWorkspaceState,
    ) => {
      setState((current) => {
        const next = updater(current);
        stateRef.current = next;
        return next;
      });
    },
    [],
  );

  const prepare = useCallback(
    async (
      target: ComparisonTarget,
      refreshEpoch?: number,
      sourceOverride?: ComparisonTarget | null,
    ) => {
      const pendingSourceFetch = pendingSourceFetchRef.current;
      if (sourceOverride === undefined && pendingSourceFetch !== null) {
        // A remote source fetch is still running for the selected source.
        // Record the new baseline and let the fetch completion prepare the
        // latest pair, so a baseline change cannot bypass the pending fetch.
        preparationEpochRef.current += 1;
        freshnessEpochRef.current += 1;
        pendingSourceTargetRef.current = target;
        updateState((current) => ({
          ...current,
          selectedTarget: target,
          freshness: current.preparedComparison ? "stale" : "unknown",
          error: null,
          errorSource: null,
          isPreparing: true,
        }));
        return;
      }

      const preparationEpoch = ++preparationEpochRef.current;
      freshnessEpochRef.current += 1;
      const source =
        sourceOverride === undefined
          ? stateRef.current.selectedSource
          : sourceOverride;
      updateState((current) => ({
        ...current,
        selectedTarget: target,
        selectedSource: source,
        freshness:
          refreshEpoch !== undefined
            ? current.freshness
            : current.preparedComparison
              ? "stale"
              : "unknown",
        error: null,
        errorSource: null,
        isPreparing: true,
      }));

      try {
        const prepared = await comparisonClient.prepare({
          path: repository.canonicalPath,
          target: target.fullName,
          ...(source === null ? {} : { source: source.fullName }),
        });
        if (
          preparationEpoch !== preparationEpochRef.current ||
          (refreshEpoch !== undefined &&
            refreshEpoch !== refreshEpochRef.current)
        ) {
          return;
        }

        freshnessEpochRef.current += 1;
        onRepositoryRefreshed(prepared.repository);
        updateState((current) => ({
          ...current,
          selectedTarget: prepared.target,
          selectedSource: prepared.source ?? null,
          preparedComparison: prepared,
          freshness: "current",
          error: null,
          errorSource: null,
          isPreparing: false,
          isRefreshing: false,
        }));
      } catch (reason: unknown) {
        if (
          preparationEpoch !== preparationEpochRef.current ||
          (refreshEpoch !== undefined &&
            refreshEpoch !== refreshEpochRef.current)
        ) {
          return;
        }

        updateState((current) => ({
          ...current,
          error: normalizeActionError(reason),
          errorSource: "preparation",
          freshness: current.preparedComparison ? "stale" : "unknown",
          isPreparing: false,
          isRefreshing: false,
        }));
      }
    },
    [
      comparisonClient,
      onRepositoryRefreshed,
      repository.canonicalPath,
      updateState,
    ],
  );

  const checkRemoteBaseline = useCallback(
    async (target: ComparisonTarget) => {
      if (pendingSourceFetchRef.current !== null) {
        // Keep the source fetch banner in place; the baseline check runs once
        // the fetch settles and the latest pair has been prepared.
        return;
      }
      if (target.kind !== "remoteTracking") {
        remoteBaselineEpochRef.current += 1;
        updateState((current) => ({
          ...current,
          remoteBaseline: "idle",
          remoteBaselineRef: null,
        }));
        return;
      }

      const remoteBaselineEpoch = ++remoteBaselineEpochRef.current;
      updateState((current) => ({
        ...current,
        remoteBaseline: "checking",
        remoteBaselineRef: target.fullName,
      }));

      try {
        const result = await comparisonClient.checkRemoteBaseline({
          path: repository.canonicalPath,
          target: target.fullName,
        });
        if (remoteBaselineEpoch !== remoteBaselineEpochRef.current) return;
        if (pendingSourceFetchRef.current !== null) return;
        updateState((current) => ({
          ...current,
          remoteBaseline: result.state === "noRemote" ? "idle" : result.state,
          remoteBaselineRef:
            result.state === "noRemote" ? null : target.fullName,
        }));
      } catch {
        if (remoteBaselineEpoch !== remoteBaselineEpochRef.current) return;
        if (pendingSourceFetchRef.current !== null) return;
        updateState((current) => ({
          ...current,
          remoteBaseline: "unreachable",
          remoteBaselineRef: target.fullName,
        }));
      }
    },
    [comparisonClient, repository.canonicalPath, updateState],
  );

  const discover = useCallback(
    async (query: string, append = false) => {
      async function requestPage(
        appendPage: boolean,
        allowContinuationRecovery: boolean,
      ): Promise<void> {
        const discoveryEpoch = ++discoveryEpochRef.current;
        const prior = stateRef.current;
        const after = appendPage ? prior.nextCursor : null;
        const targetSetToken = appendPage ? prior.targetSetToken : null;
        updateState((current) => ({
          ...current,
          query,
          isDiscovering: true,
          error: null,
          errorSource: null,
          ...(appendPage
            ? {}
            : {
                targets: [],
                nextCursor: null,
                targetSetToken: null,
                unsupportedTargetCount: 0,
              }),
        }));

        try {
          const page = await comparisonClient.listTargets({
            path: repository.canonicalPath,
            ...(query === "" ? {} : { query }),
            ...(after === null ? {} : { after }),
            ...(targetSetToken === null ? {} : { targetSetToken }),
          });
          if (discoveryEpoch !== discoveryEpochRef.current) return;

          const current = stateRef.current;
          const targets = appendPage
            ? mergeTargets(current.targets, page.targets)
            : page.targets;
          const suggested =
            preferredTarget === null &&
            current.selectedTarget === null &&
            !appendPage
              ? page.suggestedTarget
              : null;
          updateState((value) => ({
            ...value,
            targets,
            selectedTarget: value.selectedTarget ?? suggested,
            nextCursor: page.nextCursor,
            targetSetToken: page.targetSetToken,
            unsupportedTargetCount: page.unsupportedTargetCount,
            error: null,
            errorSource: null,
            isDiscovering: false,
          }));
          if (suggested !== null) {
            refreshEpochRef.current += 1;
            void prepare(suggested);
            void checkRemoteBaseline(suggested);
          }
        } catch (reason: unknown) {
          if (discoveryEpoch !== discoveryEpochRef.current) return;
          const error = normalizeActionError(reason);
          const code = error.errors[0].code;
          if (
            appendPage &&
            allowContinuationRecovery &&
            (code === comparisonErrorCodes.invalidTargetPage ||
              code === comparisonErrorCodes.targetsChanged)
          ) {
            updateState((current) => ({
              ...current,
              targets: [],
              nextCursor: null,
              targetSetToken: null,
              unsupportedTargetCount: 0,
              error: null,
              errorSource: null,
              isDiscovering: false,
            }));
            await requestPage(false, false);
            return;
          }

          updateState((current) => ({
            ...current,
            error,
            errorSource: "discovery",
            isDiscovering: false,
          }));
        }
      }

      await requestPage(append, append);
    },
    [
      checkRemoteBaseline,
      comparisonClient,
      preferredTarget,
      prepare,
      repository.canonicalPath,
      updateState,
    ],
  );

  useEffect(() => {
    let isCurrent = true;
    let expectedDiscoveryEpoch = ++discoveryEpochRef.current;
    const expectedPreparationEpoch = ++preparationEpochRef.current;
    freshnessEpochRef.current += 1;
    refreshEpochRef.current += 1;
    remoteBaselineEpochRef.current += 1;
    sourceFetchEpochRef.current += 1;
    pendingSourceFetchRef.current = null;
    pendingSourceTargetRef.current = null;
    stateRef.current = initialState;
    setState(initialState);

    const isRestorationCurrent = () =>
      isCurrent &&
      discoveryEpochRef.current === expectedDiscoveryEpoch &&
      preparationEpochRef.current === expectedPreparationEpoch;

    if (preferredTarget === null) {
      void discover("");
    } else {
      void (async () => {
        try {
          const exactTarget = await findExactTarget(
            comparisonClient,
            repository.canonicalPath,
            preferredTarget.split("/").at(-1) ?? preferredTarget,
            preferredTarget,
            isRestorationCurrent,
          );

          if (!isRestorationCurrent()) return;

          const exactSource =
            preferredSource === null
              ? undefined
              : await findExactTarget(
                  comparisonClient,
                  repository.canonicalPath,
                  preferredSource.split("/").at(-1) ?? preferredSource,
                  preferredSource,
                  isRestorationCurrent,
                );

          if (!isRestorationCurrent()) return;
          expectedDiscoveryEpoch += 1;
          await discover("");
          if (!isRestorationCurrent()) return;

          if (exactTarget) {
            updateState((current) => ({
              ...current,
              targets: mergeTargets(current.targets, [exactTarget]),
              selectedTarget: exactTarget,
              isDiscovering: false,
            }));
            void checkRemoteBaseline(exactTarget);
            const exactSourceSelection =
              exactSource !== undefined &&
              exactSource.fullName !== checkedOutSourceFullName
                ? exactSource
                : null;
            await prepare(
              exactTarget,
              undefined,
              preferredSource === null ? undefined : exactSourceSelection,
            );
          } else {
            updateState((current) => ({
              ...current,
              error: new ActionError("operation", [
                {
                  type: "NotFound",
                  code: comparisonErrorCodes.targetUnavailable,
                  message:
                    "The saved comparison target is unavailable. Choose another target.",
                },
              ]),
              errorSource: "preparation",
              isDiscovering: false,
            }));
          }
        } catch (reason: unknown) {
          if (!isRestorationCurrent()) return;
          updateState((current) => ({
            ...current,
            error: normalizeActionError(reason),
            errorSource: "preparation",
            isDiscovering: false,
          }));
        }
      })();
    }

    return () => {
      isCurrent = false;
      discoveryEpochRef.current += 1;
      preparationEpochRef.current += 1;
      freshnessEpochRef.current += 1;
      refreshEpochRef.current += 1;
      remoteBaselineEpochRef.current += 1;
      sourceFetchEpochRef.current += 1;
      pendingSourceFetchRef.current = null;
      pendingSourceTargetRef.current = null;
      if (queryTimerRef.current !== undefined) {
        window.clearTimeout(queryTimerRef.current);
      }
    };
  }, [
    checkRemoteBaseline,
    comparisonClient,
    checkedOutSourceFullName,
    discover,
    preferredSource,
    preferredTarget,
    prepare,
    repository.canonicalPath,
    updateState,
  ]);

  const selectTarget = useCallback(
    (target: ComparisonTarget) => {
      refreshEpochRef.current += 1;
      void prepare(target);
      void checkRemoteBaseline(target);
    },
    [checkRemoteBaseline, prepare],
  );

  const setQuery = useCallback(
    (query: string) => {
      discoveryEpochRef.current += 1;
      updateState((current) => ({
        ...current,
        query,
        targets: [],
        nextCursor: null,
        targetSetToken: null,
        unsupportedTargetCount: 0,
        error: null,
        errorSource: null,
        isDiscovering: true,
      }));
      if (queryTimerRef.current !== undefined) {
        window.clearTimeout(queryTimerRef.current);
      }
      queryTimerRef.current = window.setTimeout(() => {
        queryTimerRef.current = undefined;
        void discover(query);
      }, 250);
    },
    [discover, updateState],
  );

  const loadMore = useCallback(() => {
    if (
      stateRef.current.nextCursor === null ||
      stateRef.current.targetSetToken === null ||
      stateRef.current.isDiscovering
    ) {
      return;
    }
    void discover(stateRef.current.query, true);
  }, [discover]);

  const checkFreshness = useCallback(async () => {
    const current = stateRef.current;
    if (
      current.selectedTarget === null ||
      current.preparedComparison === null ||
      current.isPreparing ||
      current.isRefreshing ||
      current.selectedTarget.fullName !==
        current.preparedComparison.target.fullName ||
      current.selectedSource?.fullName !==
        current.preparedComparison.source?.fullName
    ) {
      return;
    }

    const target = current.selectedTarget.fullName;
    const source = current.preparedComparison.source?.fullName;
    const freshnessToken = current.preparedComparison.freshnessToken;
    const freshnessEpoch = ++freshnessEpochRef.current;
    updateState((value) => ({
      ...value,
      freshness: "checking",
      error: null,
      errorSource: null,
    }));

    try {
      const freshness = await comparisonClient.checkFreshness({
        path: repository.canonicalPath,
        target,
        ...(source === undefined ? {} : { source }),
        freshnessToken,
      });
      if (
        freshnessEpoch !== freshnessEpochRef.current ||
        !matchesPreparedPair(stateRef.current, target, freshnessToken)
      ) {
        return;
      }
      updateState((value) => ({ ...value, freshness: freshness.state }));
    } catch (reason: unknown) {
      if (
        freshnessEpoch !== freshnessEpochRef.current ||
        !matchesPreparedPair(stateRef.current, target, freshnessToken)
      ) {
        return;
      }
      updateState((value) => ({
        ...value,
        freshness: "unknown",
        error: normalizeActionError(reason),
        errorSource: "freshness",
      }));
    }
  }, [comparisonClient, repository.canonicalPath, updateState]);

  useEffect(() => {
    if (
      state.preparedComparison === null ||
      state.selectedTarget === null ||
      state.isPreparing ||
      state.isRefreshing ||
      state.preparedComparison.target.fullName !== state.selectedTarget.fullName
    ) {
      return;
    }

    const onFocus = () => void checkFreshness();
    window.addEventListener("focus", onFocus);
    return () => window.removeEventListener("focus", onFocus);
  }, [
    checkFreshness,
    state.isPreparing,
    state.isRefreshing,
    state.preparedComparison,
    state.selectedTarget,
  ]);

  const findExactTargetAndPrepare = useCallback(
    async (
      target: ComparisonTarget,
      refreshEpoch: number,
      sourceOverride?: ComparisonTarget | null,
    ): Promise<boolean> => {
      const exactTarget = await findExactTarget(
        comparisonClient,
        repository.canonicalPath,
        target.name,
        target.fullName,
        () => refreshEpoch === refreshEpochRef.current,
      );
      if (refreshEpoch !== refreshEpochRef.current) return false;

      if (exactTarget === undefined) {
        updateState((current) => ({
          ...current,
          selectedTarget: null,
          freshness: current.preparedComparison ? "stale" : "unknown",
          remoteBaseline:
            current.remoteBaseline === "refreshing"
              ? "idle"
              : current.remoteBaseline,
          isRefreshing: false,
        }));
        return false;
      }

      await prepare(exactTarget, refreshEpoch, sourceOverride);
      return true;
    },
    [comparisonClient, prepare, repository.canonicalPath, updateState],
  );

  const refreshSourceRemote = useCallback(
    async (source: ComparisonTarget) => {
      const sourceFetchEpoch = ++sourceFetchEpochRef.current;
      pendingSourceFetchRef.current = { source, epoch: sourceFetchEpoch };
      const startingTarget =
        stateRef.current.selectedTarget ??
        stateRef.current.preparedComparison?.target ??
        null;
      pendingSourceTargetRef.current = startingTarget;
      if (startingTarget !== null) {
        preparationEpochRef.current += 1;
        freshnessEpochRef.current += 1;
      }
      updateState((current) => ({
        ...current,
        selectedSource: source,
        freshness: current.preparedComparison ? "checking" : "unknown",
        remoteBaseline: "refreshing",
        remoteBaselineRef: source.fullName,
        error: null,
        errorSource: null,
        isPreparing: startingTarget !== null,
        isRefreshing: true,
      }));

      const settleSourceFetch = (): void => {
        if (pendingSourceFetchRef.current?.epoch === sourceFetchEpoch) {
          pendingSourceFetchRef.current = null;
        }
      };

      try {
        await comparisonClient.refreshRemoteBaseline({
          path: repository.canonicalPath,
          target: source.fullName,
        });
        settleSourceFetch();
        if (sourceFetchEpoch !== sourceFetchEpochRef.current) return;

        const prepareTarget =
          pendingSourceTargetRef.current ??
          stateRef.current.selectedTarget ??
          stateRef.current.preparedComparison?.target ??
          null;
        if (prepareTarget === null) {
          updateState((current) => ({
            ...current,
            remoteBaseline: "current",
            isPreparing: false,
            isRefreshing: false,
          }));
          return;
        }

        // Prepare only after the fetch settled, using the latest baseline the
        // user selected while it was running.
        const prepareEpoch = ++refreshEpochRef.current;
        const prepared = await findExactTargetAndPrepare(
          prepareTarget,
          prepareEpoch,
          source,
        );
        if (sourceFetchEpoch !== sourceFetchEpochRef.current) return;
        if (prepareEpoch !== refreshEpochRef.current) return;
        updateState((current) => ({
          ...current,
          remoteBaseline: prepared ? "current" : current.remoteBaseline,
          isPreparing: false,
          isRefreshing: false,
        }));
        if (prepared) void checkRemoteBaseline(prepareTarget);
      } catch (reason: unknown) {
        settleSourceFetch();
        if (sourceFetchEpoch !== sourceFetchEpochRef.current) return;
        const fetchError = normalizeActionError(reason);
        const prepareTarget =
          pendingSourceTargetRef.current ??
          stateRef.current.selectedTarget ??
          stateRef.current.preparedComparison?.target ??
          null;
        updateState((current) => ({
          ...current,
          selectedSource: source,
          freshness: current.preparedComparison ? "stale" : "unknown",
          remoteBaseline: "moved",
          remoteBaselineRef: source.fullName,
          isPreparing: prepareTarget !== null,
          isRefreshing: false,
        }));
        if (prepareTarget !== null) {
          // Fall back to the cached ref only after the fetch failed, and keep
          // the preparation error if this fallback also fails.
          const prepareEpoch = ++refreshEpochRef.current;
          await prepare(prepareTarget, prepareEpoch, source);
          if (sourceFetchEpoch !== sourceFetchEpochRef.current) return;
        }
        updateState((current) =>
          current.errorSource === null
            ? {
                ...current,
                error: fetchError,
                errorSource: "remoteBaseline",
              }
            : current,
        );
      }
    },
    [
      checkRemoteBaseline,
      comparisonClient,
      findExactTargetAndPrepare,
      prepare,
      repository.canonicalPath,
      updateState,
    ],
  );

  const cancelPendingSourceFetch = useCallback(() => {
    sourceFetchEpochRef.current += 1;
    pendingSourceFetchRef.current = null;
    pendingSourceTargetRef.current = null;
  }, []);

  const selectSource = useCallback(
    (source: ComparisonTarget) => {
      const normalized = isCheckedOutSource(source, repository) ? null : source;
      const target =
        stateRef.current.selectedTarget ??
        stateRef.current.preparedComparison?.target ??
        null;

      if (target === null) {
        // The saved baseline is still being restored. Record the choice
        // instead of invalidating the restore, so that restoration runs
        // against the selected source.
        if (normalized === null || normalized.kind !== "remoteTracking") {
          cancelPendingSourceFetch();
        }
        refreshEpochRef.current += 1;
        updateState((current) => {
          const clearingRemoteSource =
            current.selectedSource !== null &&
            current.remoteBaselineRef === current.selectedSource.fullName;
          return {
            ...current,
            selectedSource: normalized,
            remoteBaseline: clearingRemoteSource
              ? "idle"
              : current.remoteBaseline,
            remoteBaselineRef: clearingRemoteSource
              ? null
              : current.remoteBaselineRef,
            error: null,
            errorSource: null,
            isRefreshing: false,
          };
        });
        if (normalized !== null && normalized.kind === "remoteTracking") {
          void refreshSourceRemote(normalized);
        }
        return;
      }

      if (normalized !== null && normalized.kind === "remoteTracking") {
        void refreshSourceRemote(normalized);
        return;
      }

      refreshEpochRef.current += 1;
      preparationEpochRef.current += 1;
      freshnessEpochRef.current += 1;
      cancelPendingSourceFetch();
      updateState((current) => {
        const clearingRemoteSource =
          current.selectedSource !== null &&
          current.remoteBaselineRef === current.selectedSource.fullName;
        return {
          ...current,
          selectedSource: normalized,
          freshness: current.preparedComparison ? "stale" : "unknown",
          remoteBaseline: clearingRemoteSource
            ? "idle"
            : current.remoteBaseline,
          remoteBaselineRef: clearingRemoteSource
            ? null
            : current.remoteBaselineRef,
          error: null,
          errorSource: null,
          isPreparing: true,
          isRefreshing: false,
        };
      });
      void prepare(target, undefined, normalized);
    },
    [
      cancelPendingSourceFetch,
      prepare,
      refreshSourceRemote,
      repository,
      updateState,
    ],
  );

  async function refresh(): Promise<void> {
    const target = stateRef.current.selectedTarget;
    if (target === null) return;

    const refreshEpoch = ++refreshEpochRef.current;
    preparationEpochRef.current += 1;
    freshnessEpochRef.current += 1;
    updateState((current) => ({
      ...current,
      freshness: current.preparedComparison ? "checking" : "unknown",
      error: null,
      errorSource: null,
      isPreparing: false,
      isRefreshing: true,
    }));

    try {
      await findExactTargetAndPrepare(target, refreshEpoch);
    } catch (reason: unknown) {
      if (refreshEpoch !== refreshEpochRef.current) return;
      updateState((current) => ({
        ...current,
        freshness: current.preparedComparison ? "stale" : "unknown",
        error: normalizeActionError(reason),
        errorSource: "refresh",
        isRefreshing: false,
      }));
    }
  }

  async function refreshRemoteBaseline(): Promise<void> {
    const target = stateRef.current.selectedTarget;
    if (target === null || target.kind !== "remoteTracking") return;

    const refreshEpoch = ++refreshEpochRef.current;
    preparationEpochRef.current += 1;
    freshnessEpochRef.current += 1;
    updateState((current) => ({
      ...current,
      freshness: current.preparedComparison ? "checking" : "unknown",
      remoteBaseline: "refreshing",
      remoteBaselineRef: target.fullName,
      error: null,
      errorSource: null,
      isPreparing: false,
      isRefreshing: true,
    }));

    try {
      await comparisonClient.refreshRemoteBaseline({
        path: repository.canonicalPath,
        target: target.fullName,
      });
      if (refreshEpoch !== refreshEpochRef.current) return;

      const remoteBaselineEpoch = ++remoteBaselineEpochRef.current;
      const prepared = await findExactTargetAndPrepare(target, refreshEpoch);
      if (
        prepared &&
        refreshEpoch === refreshEpochRef.current &&
        remoteBaselineEpoch === remoteBaselineEpochRef.current
      ) {
        updateState((current) => ({ ...current, remoteBaseline: "current" }));
      }
    } catch (reason: unknown) {
      if (refreshEpoch !== refreshEpochRef.current) return;
      updateState((current) => ({
        ...current,
        freshness: current.preparedComparison ? "stale" : "unknown",
        remoteBaseline: "moved",
        remoteBaselineRef: target.fullName,
        error: normalizeActionError(reason),
        errorSource: "remoteBaseline",
        isRefreshing: false,
      }));
    }
  }

  function refreshRemote(): void {
    const current = stateRef.current;
    const source = current.selectedSource;
    if (
      source !== null &&
      source.kind === "remoteTracking" &&
      current.remoteBaselineRef === source.fullName
    ) {
      void refreshSourceRemote(source);
      return;
    }
    void refreshRemoteBaseline();
  }

  const cancelRemoteBaselineRefresh = useCallback(() => {
    refreshEpochRef.current += 1;
    preparationEpochRef.current += 1;
    cancelPendingSourceFetch();
    updateState((current) => ({
      ...current,
      freshness: current.preparedComparison ? "stale" : "unknown",
      remoteBaseline: "moved",
      isPreparing: false,
      isRefreshing: false,
    }));
  }, [cancelPendingSourceFetch, updateState]);

  const resetSearch = useCallback(() => {
    if (queryTimerRef.current !== undefined) {
      window.clearTimeout(queryTimerRef.current);
      queryTimerRef.current = undefined;
    }
    discoveryEpochRef.current += 1;
    void discover("");
  }, [discover]);

  const retryDiscovery = useCallback(() => {
    if (queryTimerRef.current !== undefined) {
      window.clearTimeout(queryTimerRef.current);
      queryTimerRef.current = undefined;
    }
    discoveryEpochRef.current += 1;
    void discover(stateRef.current.query);
  }, [discover]);

  const retryPreparation = useCallback(() => {
    const target = stateRef.current.selectedTarget;
    if (target === null) return;
    refreshEpochRef.current += 1;
    void prepare(target);
  }, [prepare]);

  return {
    state,
    selectTarget,
    selectSource,
    setQuery,
    loadMore,
    refresh: () => void refresh(),
    checkFreshness: () => void checkFreshness(),
    refreshRemote,
    cancelRemoteBaselineRefresh,
    resetSearch,
    retryDiscovery,
    retryPreparation,
  };
}

function isCheckedOutSource(
  source: ComparisonTarget,
  repository: RepositoryDescriptor,
): boolean {
  const head = repository.head;
  return head.kind === "branch"
    ? source.fullName === `refs/heads/${head.name}`
    : source.fullName === "HEAD";
}

function mergeTargets(
  existing: readonly ComparisonTarget[],
  incoming: readonly ComparisonTarget[],
): readonly ComparisonTarget[] {
  const targets = new Map(existing.map((target) => [target.fullName, target]));
  for (const target of incoming) targets.set(target.fullName, target);
  return [...targets.values()];
}

function matchesPreparedPair(
  state: ComparisonWorkspaceState,
  target: string,
  freshnessToken: string,
): boolean {
  return (
    state.selectedTarget?.fullName === target &&
    state.preparedComparison?.target.fullName === target &&
    state.selectedSource?.fullName ===
      state.preparedComparison.source?.fullName &&
    state.preparedComparison.freshnessToken === freshnessToken
  );
}
