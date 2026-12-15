import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisChangedFileKind } from "../../Analysis/Models/AnalysisChangedFileKind";
import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";

type FakeCapturedChangedFile = Omit<AnalysisChangedFile, "kind"> & {
  readonly kind?: AnalysisChangedFileKind;
};

/** A completed run captured from the real engine, stored as a JSON fixture. */
export interface FakeCapturedRun {
  readonly facts: readonly AnalysisFact[];
  readonly validationRemovals: readonly ValidationRemoval[];
  readonly readingModel: ReadingModel;
  readonly changedFiles: readonly FakeCapturedChangedFile[];
}
