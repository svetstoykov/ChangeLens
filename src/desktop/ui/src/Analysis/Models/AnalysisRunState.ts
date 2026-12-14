export type AnalysisRunState =
  | "pendingCapture"
  | "capturing"
  | "understandingRepository"
  | "collectingEvidence"
  | "connectingEvidence"
  | "assemblingStory"
  | "validatingAndPublishing"
  | "completed"
  | "completedWithLimitations"
  | "cancelled"
  | "failed"
  | "interrupted";

export type AnalysisTerminalRunState = Extract<
  AnalysisRunState,
  | "completed"
  | "completedWithLimitations"
  | "cancelled"
  | "failed"
  | "interrupted"
>;

export type AnalysisActiveStage = Extract<
  AnalysisRunState,
  | "capturing"
  | "understandingRepository"
  | "collectingEvidence"
  | "connectingEvidence"
  | "assemblingStory"
  | "validatingAndPublishing"
>;

export const ANALYSIS_ACTIVE_STAGE_ORDER: readonly AnalysisActiveStage[] = [
  "capturing",
  "understandingRepository",
  "collectingEvidence",
  "connectingEvidence",
  "assemblingStory",
  "validatingAndPublishing",
];
