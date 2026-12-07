import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { FindingGroups } from "../Models/FindingGroups";
import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import { countFindingsBySeverity } from "./countFindingsBySeverity";
import { listAreaEvidence } from "./listAreaEvidence";
import { projectAreaTests } from "./projectStructuralSummary";

/** Builds one numbered card per area in reading order; finding counts are null while review findings are unavailable. */
export function projectAreaCards(
  model: ReadingModel,
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
  findingGroups: FindingGroups,
  findingsAvailable: boolean,
): readonly OverviewAreaCard[] {
  return model.areas.map((area, index) => ({
    id: area.id,
    number: index + 1,
    title: area.title,
    summary: area.summary?.text ?? null,
    fileCount: new Set(
      listAreaEvidence(area, evidenceByNodeId).map((item) => item.path),
    ).size,
    findingCounts: findingsAvailable
      ? countFindingsBySeverity(findingGroups.byAreaId.get(area.id) ?? [])
      : null,
    tests: projectAreaTests(model.structural, area.id),
  }));
}
