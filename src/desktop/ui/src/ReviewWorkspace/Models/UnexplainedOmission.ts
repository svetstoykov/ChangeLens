import type { ReadingOmissionSourceKind } from "../../Analysis/Models/ReadingOmissionSourceKind";

/** One run-level omission summary projected for the Unexplained files explanation panel. */
export interface UnexplainedOmission {
  readonly key: string;
  readonly sourceKind: ReadingOmissionSourceKind;
  readonly label: string;
  readonly reason: string;
  readonly totalCount: number;
  readonly resolvedSampleCount: number;
  readonly hasUnsampledFiles: boolean;
  readonly sampledPaths: readonly string[];
}
