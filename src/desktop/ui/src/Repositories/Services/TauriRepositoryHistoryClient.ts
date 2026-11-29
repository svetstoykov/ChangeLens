import { invokeAction } from "../../Actions/Services/invokeAction";
import type { RepositoryHistoryClient } from "../Interfaces/RepositoryHistoryClient";
import type { RepositoryHistory } from "../Models/RepositoryHistory";
import type { RepositoryRestoreResult } from "../Models/RepositoryRestoreResult";

export class TauriRepositoryHistoryClient implements RepositoryHistoryClient {
  async restoreLastRepository(): Promise<RepositoryRestoreResult> {
    return invokeAction<RepositoryRestoreResult>("repository_restore_last");
  }

  async listRecentRepositories(): Promise<RepositoryHistory> {
    return invokeAction<RepositoryHistory>("repository_list_recent");
  }

  async removeRecentRepository(repositoryId: string): Promise<void> {
    await invokeAction<void>("repository_remove_recent", { repositoryId });
  }
}
