import type { AnalysisRunHistoryEntry } from "./AnalysisRunHistoryEntry";

export interface AnalysisListRunsResult {
  readonly runs: readonly AnalysisRunHistoryEntry[];
}
