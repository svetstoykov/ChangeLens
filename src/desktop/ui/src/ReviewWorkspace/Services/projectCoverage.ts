import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingLimitation } from "../../Analysis/Models/ReadingLimitation";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { changedFilesCapturedFactKind } from "../Constants/analysisFactKinds";
import type { OverviewCoverage } from "../Models/OverviewCoverage";
import type { OverviewCoverageFile } from "../Models/OverviewCoverageFile";
import type { OverviewCoverageGroup } from "../Models/OverviewCoverageGroup";
import { describeLimitationReason } from "./describeLimitationReason";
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
  const collectLimitations = (
    file: AnalysisChangedFile,
  ): readonly ReadingLimitation[] =>
    model.limitations.filter(
      (limitation) =>
        (limitation.kind === "fileNotRead" ||
          limitation.kind === "fileNotQuoted") &&
        (limitation.path === file.path ||
          (file.previousPath !== null &&
            limitation.path === file.previousPath)),
    );

  const buildDetails = (
    limitations: readonly ReadingLimitation[],
    withheld: boolean,
  ): readonly string[] => {
    const lines: string[] = [];
    const seen = new Set<string>();

    if (withheld && !seen.has("Withheld")) {
      lines.push("Withheld");
      seen.add("Withheld");
    }

    for (const limitation of limitations) {
      const prefix =
        limitation.kind === "fileNotRead"
          ? "Not read by analysis: "
          : "Not quoted: ";
      const line = `${prefix}${describeLimitationReason(limitation.detail)}`;
      if (!seen.has(line)) {
        seen.add(line);
        lines.push(line);
      }
    }
    return lines;
  };

  const classify = (
    file: AnalysisChangedFile,
    limitations: readonly ReadingLimitation[],
  ): GroupKey => {
    if (file.withheld) return "withheld";
    if (limitations.some((l) => l.kind === "fileNotRead")) return "notRead";
    if (limitations.some((l) => l.kind === "fileNotQuoted")) return "notQuoted";
    return "notCited";
  };

  const classified = files.map((file) => {
    const limitations = collectLimitations(file);
    const group = classify(file, limitations);

    const details = buildDetails(limitations, file.withheld);
    const limitationDetails = file.withheld ? details.slice(1) : details;
    const onlyLimitation =
      limitations.length === 1 ? limitations[0] : undefined;
    const detail =
      onlyLimitation !== undefined &&
      !file.withheld &&
      ((group === "notRead" && onlyLimitation.kind === "fileNotRead") ||
        (group === "notQuoted" && onlyLimitation.kind === "fileNotQuoted"))
        ? describeLimitationReason(onlyLimitation.detail)
        : limitationDetails.length > 0
          ? limitationDetails.join(" · ")
          : null;

    return { file, group, detail, details };
  });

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
      details: value.details,
    }));
    return [{ key: groupKey, label: groupLabels[groupKey], files: rows }];
  });
}
