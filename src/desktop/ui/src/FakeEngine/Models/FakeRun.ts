import type { AnalysisFindingCounts } from "../../Analysis/Models/AnalysisFindingCounts";
import type { AnalysisRunFreshness } from "../../Analysis/Models/AnalysisRunFreshness";
import type {
  AnalysisActiveStage,
  AnalysisTerminalRunState,
} from "../../Analysis/Models/AnalysisRunState";
import type { PreparedComparison } from "../../Comparisons/Models/PreparedComparison";

export interface FakeRun {
  readonly runId: string;
  readonly path: string;
  readonly prepared: PreparedComparison;
  readonly requestedAt: number;
  readonly changeContextProvided: boolean;
  cancelledAt: number | null;
  readonly terminalState?: AnalysisTerminalRunState;
  readonly terminalAt?: number;
  readonly failureCode?: string;
  readonly findingCounts?: AnalysisFindingCounts;
  readonly listedFreshness?: AnalysisRunFreshness;
  /** Keeps a seeded run non-terminal at this stage until it is cancelled. */
  readonly pinnedState?: AnalysisActiveStage;
}
