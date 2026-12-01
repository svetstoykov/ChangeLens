import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingLimitationKind } from "../../Analysis/Models/ReadingLimitationKind";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { changedFilesCapturedFactKind } from "../Constants/analysisFactKinds";
import type { OverviewCoverage } from "../Models/OverviewCoverage";
import type { OverviewCoverageFile } from "../Models/OverviewCoverageFile";
import type { OverviewCoverageGroup } from "../Models/OverviewCoverageGroup";
import { keyByOccurrence } from "./keyByOccurrence";
import { listAreaEvidence } from "./listAreaEvidence";

type GroupKey = OverviewCoverageGroup["key"];

const groupLabels: Readonly<Record<GroupKey, string>> = {
  withheld: "Withheld",
  notRead: "Not read by analysis",
  notQuoted: "Not quoted",
  notCited: "Not cited by any area",
};

const groupOrder: readonly GroupKey[] = [
  "withheld",
  "notRead",
  "notQuoted",
  "notCited",
];

/** Counts the changed files the areas cite and groups the changed files they leave unexplained by reason. */
export function projectCoverage(
  model: ReadingModel,
  changedFiles: readonly AnalysisChangedFile[] | null,
  facts: readonly AnalysisFact[],
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
): OverviewCoverage {
  const explainedPaths = new Set(
    model.areas.flatMap((area) =>
      listAreaEvidence(area, evidenceByNodeId)
        .filter((item) => item.isChangedFile)
        .map((item) => item.path),
    ),
  );
  const capturedCount =
    facts.find((fact) => fact.kind === changedFilesCapturedFactKind)?.count ??
    null;
  return {
    explained: explainedPaths.size,
    changed: changedFiles === null ? capturedCount : changedFiles.length,
    unexplained:
      changedFiles === null
        ? null
        : groupUnexplained(
            changedFiles.filter((file) => !explainedPaths.has(file.path)),
            model,
          ),
  };
}

function groupUnexplained(
  files: readonly AnalysisChangedFile[],
  model: ReadingModel,
): readonly OverviewCoverageGroup[] {
  const limitationDetail = (
    kind: ReadingLimitationKind,
    path: string,
  ): string | null =>
    model.limitations.find(
      (limitation) => limitation.kind === kind && limitation.path === path,
    )?.detail ?? null;

  const classify = (
    file: AnalysisChangedFile,
  ): { group: GroupKey; detail: string | null } => {
    if (file.withheld) return { group: "withheld", detail: null };
    const notRead = limitationDetail("fileNotRead", file.path);
    if (notRead !== null) return { group: "notRead", detail: notRead };
    const notQuoted = limitationDetail("fileNotQuoted", file.path);
    if (notQuoted !== null) return { group: "notQuoted", detail: notQuoted };
    return { group: "notCited", detail: null };
  };

  const classified = files.map((file) => ({ file, ...classify(file) }));
  return groupOrder.flatMap((groupKey) => {
    const members = classified.filter(({ group }) => group === groupKey);
    if (members.length === 0) return [];
    const rows: readonly OverviewCoverageFile[] = keyByOccurrence(
      members,
      ({ file }) => file.path,
    ).map(({ key, value }) => ({
      key,
      path: value.file.path,
      previousPath: value.file.previousPath,
      status: value.file.status,
      detail: value.detail,
    }));
    return [{ key: groupKey, label: groupLabels[groupKey], files: rows }];
  });
}
