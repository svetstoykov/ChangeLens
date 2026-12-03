import type { CodeViewMode } from "./CodeViewMode";
import type { DiffLayoutMode } from "./DiffLayoutMode";
import type { WorkspaceTab } from "./WorkspaceTab";

export interface DestinationCodeState {
  readonly selectedFilePath: string | null;
  readonly tab: WorkspaceTab | null;
  readonly codeModeByFile: ReadonlyMap<string, CodeViewMode>;
  readonly diffLayout: DiffLayoutMode;
  readonly activeMarkerId: string | null;
}
