import { invokeAction } from "../../Actions/Services/invokeAction";
import type { RepositoryClient } from "../Interfaces/RepositoryClient";
import type { OpenedRepository } from "../Models/OpenedRepository";

export class TauriRepositoryClient implements RepositoryClient {
  async openRepository(path: string): Promise<OpenedRepository> {
    return invokeAction<OpenedRepository>("repository_open", { path });
  }
}
