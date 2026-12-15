import type { AnalysisChangedFileKind } from "./AnalysisChangedFileKind";
import type { AnalysisChangedFileStatus } from "./AnalysisChangedFileStatus";

export interface AnalysisChangedFile {
  readonly path: string;
  readonly previousPath: string | null;
  readonly status: AnalysisChangedFileStatus;
  readonly withheld: boolean;
  readonly kind: AnalysisChangedFileKind;
}
