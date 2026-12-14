import { useCallback, useEffect, useState } from "react";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { ActionError } from "../../Actions/Models/ActionError";
import type { AnalysisClient } from "../../Analysis/Interfaces/AnalysisClient";
import type { AnalysisRunHistoryEntry } from "../../Analysis/Models/AnalysisRunHistoryEntry";

export type AnalysisHistoryState =
  | { readonly status: "loading" }
  | {
      readonly status: "loaded";
      readonly runs: readonly AnalysisRunHistoryEntry[];
    }
  | { readonly status: "failed"; readonly error: ActionError };

export interface UseAnalysisHistoryResult {
  readonly state: AnalysisHistoryState;
  readonly reload: () => void;
  readonly removeRun: (runId: string) => void;
}

export function useAnalysisHistory(
  analysisClient: AnalysisClient,
  repositoryPath: string,
): UseAnalysisHistoryResult {
  const [state, setState] = useState<AnalysisHistoryState>({
    status: "loading",
  });
  const [generation, setGeneration] = useState(0);

  useEffect(() => {
    let isCurrent = true;

    analysisClient
      .listRuns(repositoryPath)
      .then((result) => {
        if (isCurrent) {
          setState({ status: "loaded", runs: result.runs });
        }
      })
      .catch((reason: unknown) => {
        if (isCurrent) {
          setState({ status: "failed", error: normalizeActionError(reason) });
        }
      });

    return () => {
      isCurrent = false;
    };
  }, [analysisClient, repositoryPath, generation]);

  const reload = useCallback(() => {
    setState({ status: "loading" });
    setGeneration((current) => current + 1);
  }, []);

  const removeRun = useCallback((runId: string) => {
    setState((current) =>
      current.status === "loaded"
        ? {
            status: "loaded",
            runs: current.runs.filter((run) => run.runId !== runId),
          }
        : current,
    );
  }, []);

  return { state, reload, removeRun };
}
