import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";
import type { FakeFile } from "./FakeFile";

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
}
