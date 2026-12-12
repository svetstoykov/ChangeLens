import type { AnalysisLastRun } from "./AnalysisLastRun";

export type AnalysisGetLastResult =
  | { readonly state: "none" }
  | { readonly state: "found"; readonly run: AnalysisLastRun };
