import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisRunSummary } from "../../Analysis/Models/AnalysisRunSummary";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { ReviewOverview } from "../Models/ReviewOverview";
import { countFindingsBySeverity } from "./countFindingsBySeverity";
import { groupFindingsByArea } from "./groupFindingsByArea";
import { keyByOccurrence } from "./keyByOccurrence";
import { projectAreaCards } from "./projectAreaCards";
import { projectChecks } from "./projectChecks";
import { projectCoverage } from "./projectCoverage";
import { projectOutcome } from "./projectOutcome";
import { projectStructuralSummary } from "./projectStructuralSummary";
import { projectThesis } from "./projectThesis";
import { projectTriage } from "./projectTriage";

/** Projects a completed run's reading model and changed files into everything the overview and rail show; changed files are null until loaded. */
export function projectReviewOverview(
  summary: AnalysisRunSummary,
  model: ReadingModel,
  quoteIndex: ClaimQuoteIndex,
  changedFiles: readonly AnalysisChangedFile[] | null,
): ReviewOverview {
  const evidenceByNodeId = new Map(
    model.evidence.map((item) => [item.nodeId, item] as const),
  );
  const outcome = projectOutcome(model);
  const findingsAvailable = outcome.kind === "available";
  const findingGroups = groupFindingsByArea(model);
  const structural = projectStructuralSummary(model.structural);
  return {
    thesis: projectThesis(model, summary.changeContextProvided),
    outcome,
    severityCounts: findingsAvailable
      ? countFindingsBySeverity(model.findings)
      : null,
    triage: findingsAvailable ? projectTriage(model, quoteIndex) : [],
    coverage: projectCoverage(
      model,
      changedFiles,
      summary.facts,
      evidenceByNodeId,
    ),
    uncommittedNotices: keyByOccurrence(
      model.limitations.filter(
        (limitation) => limitation.kind === "uncommittedWorkExcluded",
      ),
      (limitation) => limitation.path ?? "run",
    ).map(({ key, value }) => ({ key, value: value.detail })),
    areaCards: projectAreaCards(
      model,
      evidenceByNodeId,
      findingGroups,
      findingsAvailable,
    ),
    structural,
    findingGroups,
    acrossTheChangeCounts:
      findingsAvailable && findingGroups.acrossTheChange.length > 0
        ? countFindingsBySeverity(findingGroups.acrossTheChange)
        : null,
    checks: projectChecks(
      model,
      outcome,
      summary.validationRemovals,
      structural,
    ),
  };
}
