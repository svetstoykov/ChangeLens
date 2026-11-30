import type { AnalysisFileState } from "../../Analysis/Models/AnalysisFileState";

export interface FakeFileSide {
  readonly state: AnalysisFileState;
  readonly text: string | null;
  readonly redactedLineCount: number;
  readonly exceededAnalysisBlobLimit: boolean;
}
