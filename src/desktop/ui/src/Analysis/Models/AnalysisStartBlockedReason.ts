export type AnalysisStartBlockedReason =
  | "comparisonNotReady"
  | "noCommittedChanges"
  | "conflicts"
  | "providerNotConfigured";
