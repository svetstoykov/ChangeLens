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
  const citedChangedFiles = model.areas.flatMap((area) =>
    listAreaEvidence(area, evidenceByNodeId).filter(
      (item) => item.isChangedFile,
    ),
  );
  if (changedFiles === null) {
    const capturedCount =
      facts.find((fact) => fact.kind === changedFilesCapturedFactKind)?.count ??
      null;
    return {
      explained: new Set(citedChangedFiles.map((item) => item.path)).size,
      changed: capturedCount,
      unexplained: null,
    };
  }

  const citedPaths = (side: ReadingEvidence["side"]): ReadonlySet<string> =>
    new Set(
      citedChangedFiles
        .filter((item) => item.side === side)
        .map((item) => item.path),
    );
  const citedAfterPaths = citedPaths("after");
  const citedBeforePaths = citedPaths("before");
  const unexplained = changedFiles.filter(
    (file) =>
      !citedAfterPaths.has(file.path) &&
      !citedBeforePaths.has(file.previousPath ?? file.path),
  );
  return {
    explained: changedFiles.length - unexplained.length,
    changed: changedFiles.length,
    unexplained: groupUnexplained(unexplained, model),
  };
}

function groupUnexplained(
  files: readonly AnalysisChangedFile[],
  model: ReadingModel,
): readonly OverviewCoverageGroup[] {
  const limitationDetail = (
    kind: ReadingLimitationKind,
    file: AnalysisChangedFile,
  ): string | null => {
    const detailFor = (path: string): string | undefined =>
      model.limitations.find(
        (limitation) => limitation.kind === kind && limitation.path === path,
      )?.detail;
    return (
      detailFor(file.path) ??
      (file.previousPath === null ? undefined : detailFor(file.previousPath)) ??
      null
    );
  };

  const classify = (
    file: AnalysisChangedFile,
  ): { group: GroupKey; detail: string | null } => {
    if (file.withheld) return { group: "withheld", detail: null };
    const notRead = limitationDetail("fileNotRead", file);
    if (notRead !== null) return { group: "notRead", detail: notRead };
    const notQuoted = limitationDetail("fileNotQuoted", file);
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
