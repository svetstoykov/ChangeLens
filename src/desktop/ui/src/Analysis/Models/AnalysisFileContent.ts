import type { ReadingSide } from "./ReadingSide";
import type { AnalysisFileState } from "./AnalysisFileState";
import type { AnalysisFileStatus } from "./AnalysisFileStatus";
import type { AnalysisLineRange } from "./AnalysisLineRange";

export interface AnalysisFileContent {
  readonly path: string;
  readonly previousPath: string | null;
  readonly status: AnalysisFileStatus;
  readonly side: ReadingSide;
  readonly state: AnalysisFileState;
  readonly text: string | null;
  readonly redactedLineCount: number;
  readonly changedLines: readonly AnalysisLineRange[] | null;
  readonly exceededAnalysisBlobLimit: boolean;
}
