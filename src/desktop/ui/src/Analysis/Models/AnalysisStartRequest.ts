export interface AnalysisStartRequest {
  readonly source?: string;
  readonly target: string;
  readonly freshnessToken: string;
  readonly changeContext: string | null;
}
