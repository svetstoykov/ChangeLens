export type AnalysisFactKind =
  | "changedFilesCaptured"
  | "excludedUncommittedFiles"
  | "repositoryStackDetected"
  | "changedSymbolsExtracted"
  | "relatedTestsLinked"
  | "correspondenceCandidates"
  | "disclosedEvidenceNodes"
  | "validationRemovals";
