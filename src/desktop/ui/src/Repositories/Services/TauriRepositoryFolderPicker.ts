import { invokeAction } from "../../Actions/Services/invokeAction";
import type { RepositoryFolderPicker } from "../Interfaces/RepositoryFolderPicker";

export class TauriRepositoryFolderPicker implements RepositoryFolderPicker {
  async selectFolder(): Promise<string | null> {
    return invokeAction<string | null>("select_repository_folder");
  }
}
