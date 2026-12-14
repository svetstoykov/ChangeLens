import type { AnalysisFindingCounts } from "../../Analysis/Models/AnalysisFindingCounts";
import type { AnalysisRunFreshness } from "../../Analysis/Models/AnalysisRunFreshness";
import type { AnalysisTerminalRunState } from "../../Analysis/Models/AnalysisRunState";
import type { ComparisonTarget } from "../../Comparisons/Models/ComparisonTarget";

/**
 * A terminal run a fake scenario seeds into the in-memory run store, so the
 * History destination has rows before the current session starts any runs.
 */
export interface FakeHistoryRun {
  readonly runId: string;
  readonly requestedAt: number;
  readonly terminalAt: number;
  readonly state: AnalysisTerminalRunState;
  readonly target: ComparisonTarget;
  readonly source?: ComparisonTarget;
  readonly freshness: AnalysisRunFreshness;
  readonly failureCode?: string;
  readonly findingCounts?: AnalysisFindingCounts;
  readonly excludedUncommittedTotal?: number;
}
