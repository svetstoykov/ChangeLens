import type { AnalysisFactKind } from "./AnalysisFactKind";

export interface AnalysisFact {
  readonly kind: AnalysisFactKind;
  readonly count: number;
  readonly detail: string | null;
}
