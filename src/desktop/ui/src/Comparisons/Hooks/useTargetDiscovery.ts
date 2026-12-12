import { useCallback, useEffect, useRef, useState } from "react";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { ComparisonClient } from "../Interfaces/ComparisonClient";
import type { ComparisonTarget } from "../Models/ComparisonTarget";
import { comparisonErrorCodes } from "../Constants/comparisonErrorCodes";

interface UseTargetDiscoveryOptions {
  readonly comparisonClient: ComparisonClient;
  readonly path: string;
}

export interface TargetDiscovery {
  readonly query: string;
  readonly targets: readonly ComparisonTarget[];
  readonly nextCursor: string | null;
  readonly unsupportedTargetCount: number;
  readonly isDiscovering: boolean;
  readonly discoveryFailed: boolean;
  readonly setQuery: (query: string) => void;
  readonly loadMore: () => void;
  readonly retry: () => void;
}

interface TargetDiscoveryState {
  readonly query: string;
  readonly targets: readonly ComparisonTarget[];
  readonly nextCursor: string | null;
  readonly targetSetToken: string | null;
  readonly unsupportedTargetCount: number;
  readonly isDiscovering: boolean;
  readonly discoveryFailed: boolean;
}

const initialState: TargetDiscoveryState = {
  query: "",
  targets: [],
  nextCursor: null,
  targetSetToken: null,
  unsupportedTargetCount: 0,
  isDiscovering: true,
  discoveryFailed: false,
};

export function useTargetDiscovery({
  comparisonClient,
  path,
}: UseTargetDiscoveryOptions): TargetDiscovery {
  const [state, setState] = useState<TargetDiscoveryState>(initialState);
  const stateRef = useRef(state);
  const discoveryEpochRef = useRef(0);
  const queryTimerRef = useRef<number | undefined>(undefined);

  const updateState = useCallback(
    (updater: (current: TargetDiscoveryState) => TargetDiscoveryState) => {
      setState((current) => {
        const next = updater(current);
        stateRef.current = next;
        return next;
      });
    },
    [],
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
          discoveryFailed: false,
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
            path,
            ...(query === "" ? {} : { query }),
            ...(after === null ? {} : { after }),
            ...(targetSetToken === null ? {} : { targetSetToken }),
          });
          if (discoveryEpoch !== discoveryEpochRef.current) return;

          const current = stateRef.current;
          updateState((value) => ({
            ...value,
            targets: appendPage
              ? mergeTargets(current.targets, page.targets)
              : page.targets,
            nextCursor: page.nextCursor,
            targetSetToken: page.targetSetToken,
            unsupportedTargetCount: page.unsupportedTargetCount,
            isDiscovering: false,
          }));
        } catch (reason: unknown) {
          if (discoveryEpoch !== discoveryEpochRef.current) return;
          const code = normalizeActionError(reason).errors[0].code;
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
              isDiscovering: false,
            }));
            await requestPage(false, false);
            return;
          }

          updateState((current) => ({
            ...current,
            isDiscovering: false,
            discoveryFailed: true,
          }));
        }
      }

      await requestPage(append, append);
    },
    [comparisonClient, path, updateState],
  );

  useEffect(() => {
    void discover("");

    return () => {
      discoveryEpochRef.current += 1;
      if (queryTimerRef.current !== undefined) {
        window.clearTimeout(queryTimerRef.current);
      }
    };
  }, [discover]);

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
        isDiscovering: true,
        discoveryFailed: false,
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
    const current = stateRef.current;
    if (
      current.nextCursor === null ||
      current.targetSetToken === null ||
      current.isDiscovering
    ) {
      return;
    }
    void discover(current.query, true);
  }, [discover]);

  const retry = useCallback(() => {
    if (queryTimerRef.current !== undefined) {
      window.clearTimeout(queryTimerRef.current);
      queryTimerRef.current = undefined;
    }
    discoveryEpochRef.current += 1;
    void discover(stateRef.current.query);
  }, [discover]);

  return {
    query: state.query,
    targets: state.targets,
    nextCursor: state.nextCursor,
    unsupportedTargetCount: state.unsupportedTargetCount,
    isDiscovering: state.isDiscovering,
    discoveryFailed: state.discoveryFailed,
    setQuery,
    loadMore,
    retry,
  };
}

function mergeTargets(
  existing: readonly ComparisonTarget[],
  incoming: readonly ComparisonTarget[],
): readonly ComparisonTarget[] {
  const targets = new Map(existing.map((target) => [target.fullName, target]));
  for (const target of incoming) targets.set(target.fullName, target);
  return [...targets.values()];
}
