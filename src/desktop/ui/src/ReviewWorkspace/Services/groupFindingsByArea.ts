import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { findingSeverityOrder } from "../Constants/findingConstants";
import type { FindingGroups } from "../Models/FindingGroups";

/** Splits findings into per-area lists and the findings that belong to no area, most severe first. */
export function groupFindingsByArea(model: ReadingModel): FindingGroups {
  const knownAreaIds = new Set(model.areas.map((area) => area.id));
  const byAreaId = new Map<string, ReadingFinding[]>();
  const acrossTheChange: ReadingFinding[] = [];
  for (const finding of sortBySeverity(model.findings)) {
    if (finding.areaId === null || !knownAreaIds.has(finding.areaId)) {
      acrossTheChange.push(finding);
      continue;
    }
    const inArea = byAreaId.get(finding.areaId) ?? [];
    inArea.push(finding);
    byAreaId.set(finding.areaId, inArea);
  }
  return { byAreaId, acrossTheChange };
}

export function sortBySeverity(
  findings: readonly ReadingFinding[],
): readonly ReadingFinding[] {
  return [...findings].sort(
    (left, right) =>
      findingSeverityOrder.indexOf(left.severity) -
      findingSeverityOrder.indexOf(right.severity),
  );
}
