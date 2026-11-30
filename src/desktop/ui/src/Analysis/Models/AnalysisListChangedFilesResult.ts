import type { AnalysisChangedFile } from "./AnalysisChangedFile";

export interface AnalysisListChangedFilesResult {
  readonly files: readonly AnalysisChangedFile[];
}
