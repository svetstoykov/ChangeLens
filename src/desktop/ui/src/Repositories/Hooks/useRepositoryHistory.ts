import { useState } from "react";
import type { ActionError } from "../../Actions/Models/ActionError";
import { isLocalStateError } from "../../Actions/Services/isLocalStateError";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { RepositoryHistoryClient } from "../Interfaces/RepositoryHistoryClient";
import type { RepositoryHistory } from "../Models/RepositoryHistory";

export interface RepositoryHistoryController {
  readonly history: RepositoryHistory;
  readonly historyError: ActionError | null;
  readonly setHistory: (history: RepositoryHistory) => void;
  readonly setHistoryError: (error: ActionError | null) => void;
  readonly refreshHistory: () => Promise<void>;
}

export function useRepositoryHistory(
  repositoryHistoryClient: RepositoryHistoryClient,
  onLocalStateError: (error: ActionError) => void,
): RepositoryHistoryController {
  const [history, setHistory] = useState<RepositoryHistory>({
    lastRepositoryId: null,
    repositories: [],
  });
  const [historyError, setHistoryError] = useState<ActionError | null>(null);

  async function refreshHistory(): Promise<void> {
    try {
      setHistory(await repositoryHistoryClient.listRecentRepositories());
      setHistoryError(null);
    } catch (reason: unknown) {
      const error = normalizeActionError(reason);
      if (isLocalStateError(error)) {
        onLocalStateError(error);
      } else {
        setHistoryError(error);
      }
    }
  }

  return { history, historyError, setHistory, setHistoryError, refreshHistory };
}
