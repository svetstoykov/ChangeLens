import type { AnalysisChangedFileStatus } from "../../Analysis/Models/AnalysisChangedFileStatus";
import type { OverviewChangedFileArea } from "./OverviewChangedFileArea";
import type { WorkspaceDestination } from "./WorkspaceDestination";

export interface OverviewChangedFile {
  readonly key: string;
  readonly path: string;
  readonly previousPath: string | null;
  readonly status: AnalysisChangedFileStatus;
  readonly withheld: boolean;
  readonly explainingAreas: readonly OverviewChangedFileArea[];
  readonly detail: string | null;
  readonly targetDestination: WorkspaceDestination;
}
