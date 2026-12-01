import { useEffect, useState } from "react";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { AnalysisClient } from "../../Analysis/Interfaces/AnalysisClient";
import type { RunChangedFilesState } from "../Models/RunChangedFilesState";

interface LoadedState {
  readonly runId: string;
  readonly state: RunChangedFilesState;
}

export function useRunChangedFiles(
  analysisClient: AnalysisClient,
  runId: string,
): RunChangedFilesState {
  const [loaded, setLoaded] = useState<LoadedState | null>(null);

  useEffect(() => {
    let isActive = true;
    analysisClient
      .listChangedFiles(runId)
      .then((result) => {
        if (isActive) {
          setLoaded({ runId, state: { kind: "loaded", files: result.files } });
        }
      })
      .catch((error: unknown) => {
        if (isActive) {
          setLoaded({
            runId,
            state: { kind: "failed", error: normalizeActionError(error) },
          });
        }
      });
    return () => {
      isActive = false;
    };
  }, [analysisClient, runId]);

  return loaded?.runId === runId ? loaded.state : { kind: "loading" };
}
