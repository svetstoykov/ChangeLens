export interface AnalysisComparison {
  readonly source?: string;
  readonly target: string;
  readonly targetRevision: string;
  readonly freshnessToken: string;
}
