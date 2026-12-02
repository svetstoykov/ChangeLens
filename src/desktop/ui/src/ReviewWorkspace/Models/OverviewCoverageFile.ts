import type { AnalysisChangedFileStatus } from "../../Analysis/Models/AnalysisChangedFileStatus";

export interface OverviewCoverageFile {
  readonly key: string;
  readonly path: string;
  readonly previousPath: string | null;
  readonly status: AnalysisChangedFileStatus;
  readonly detail: string | null;
  readonly details: readonly string[];
}
