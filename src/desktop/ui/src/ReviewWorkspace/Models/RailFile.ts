import type { AnalysisFileStatus } from "../../Analysis/Models/AnalysisFileStatus";

/** A file listed under the selected rail destination. `note` is a short rail summary; `details` lists all matching limitation reasons for unexplained files. */
export interface RailFile {
  readonly key: string;
  readonly path: string;
  readonly previousPath: string | null;
  readonly status: AnalysisFileStatus;
  readonly changed: boolean;
  readonly withheld: boolean;
  readonly unexplained: boolean;
  readonly note: string | null;
  readonly details: readonly string[];
}
