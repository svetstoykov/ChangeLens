import type { AnalysisFindingCounts } from "./AnalysisFindingCounts";
import type { AnalysisRunFreshness } from "./AnalysisRunFreshness";
import type { AnalysisTerminalRunState } from "./AnalysisRunState";

export interface AnalysisRunHistoryEntry {
  readonly runId: string;
  readonly requestedAt: number;
  readonly terminalAt: number;
  readonly state: AnalysisTerminalRunState;
  readonly target: string;
  readonly source?: string;
  readonly failureCode?: string;
  readonly findingCounts?: AnalysisFindingCounts;
  readonly excludedUncommittedTotal: number;
  readonly freshness: AnalysisRunFreshness;
}
