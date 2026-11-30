import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { changedFilesCapturedFactKind } from "../Constants/analysisFactKinds";
import { listAreaEvidence } from "./listAreaEvidence";
import { pluralize } from "./pluralize";

/** Describes how many changed files the areas explain, such as "5 areas explain 29 of 34 changed files". */
export function projectCoverage(
  model: ReadingModel,
  facts: readonly AnalysisFact[],
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
): string {
  const explainedPaths = new Set(
    model.areas.flatMap((area) =>
      listAreaEvidence(area, evidenceByNodeId)
        .filter((item) => item.isChangedFile)
        .map((item) => item.path),
    ),
  );
  const explained = explainedPaths.size;
  const areaCount = model.areas.length;
  const changedFiles =
    facts.find((fact) => fact.kind === changedFilesCapturedFactKind)?.count ??
    null;
  const subject = `${areaCount} ${pluralize(areaCount, "area explains", "areas explain")}`;
  if (changedFiles === null) {
    return `${subject} ${explained} changed ${pluralize(explained, "file", "files")}`;
  }
  return `${subject} ${explained} of ${changedFiles} changed ${pluralize(changedFiles, "file", "files")}`;
}
