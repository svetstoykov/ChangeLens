import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";
import type { ComparisonTarget } from "../../Comparisons/Models/ComparisonTarget";
import type { RepositoryDescriptor } from "../../Repositories/Models/RepositoryDescriptor";
import type { FakeFile } from "./FakeFile";
import type { FakeHistoryRun } from "./FakeHistoryRun";

/**
 * The completed-run shape a fake run reports. A `changeContextProvided` of
 * null keeps the value from the start request. When `files` is set,
 * `getFileContent` resolves from these files instead of composing from the
 * scenario evidence.
 */
export interface FakeScenario {
  readonly completionState: "completed" | "completedWithLimitations";
  readonly readingModel: ReadingModel;
  readonly changedFiles: readonly AnalysisChangedFile[];
  readonly facts: readonly AnalysisFact[];
  readonly validationRemovals: readonly ValidationRemoval[];
  readonly changeContextProvided: boolean | null;
  readonly files?: readonly FakeFile[];
  /** Repository and target list the scenario exposes instead of the default sample. */
  readonly repository?: RepositoryDescriptor;
  readonly targets?: readonly ComparisonTarget[];
  /** Source branch used to simulate a revision change during freshness checks. */
  readonly source?: ComparisonTarget;
  /**
   * Revision the scenario's source ref reports on freshness checks after it
   * moved, so the stale indicator can be exercised.
   */
  readonly movedSourceRevision?: string;
  /** Terminal runs seeded into the fake engine's history for this scenario. */
  readonly historyRuns?: readonly FakeHistoryRun[];
}
