import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingLimitation } from "../../Analysis/Models/ReadingLimitation";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { changedFilesCapturedFactKind } from "../Constants/analysisFactKinds";
import type { OverviewChangedFile } from "../Models/OverviewChangedFile";
import type { OverviewChangedFileArea } from "../Models/OverviewChangedFileArea";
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
      files: null,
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
  const unexplainedDetails = buildUnexplainedFileDetails(unexplained, model);
  const files = projectChangedFiles(
    changedFiles,
    model,
    evidenceByNodeId,
    unexplainedDetails,
  );
  return {
    explained: changedFiles.length - unexplained.length,
    changed: changedFiles.length,
    unexplained: groupUnexplained(unexplained, model),
    files,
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

function computeUnexplainedDetail(
  file: AnalysisChangedFile,
  limitations: readonly ReadingLimitation[],
  group: GroupKey,
): string | null {
  const lines: string[] = [];
  const seen = new Set<string>();
  if (file.withheld && !seen.has("Withheld")) {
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
  const limitationDetails = file.withheld ? lines.slice(1) : lines;
  const onlyLimitation = limitations.length === 1 ? limitations[0] : undefined;
  if (
    onlyLimitation !== undefined &&
    !file.withheld &&
    ((group === "notRead" && onlyLimitation.kind === "fileNotRead") ||
      (group === "notQuoted" && onlyLimitation.kind === "fileNotQuoted"))
  ) {
    return describeLimitationReason(onlyLimitation.detail);
  }
  return limitationDetails.length > 0 ? limitationDetails.join(" · ") : null;
}

function buildUnexplainedFileDetails(
  unexplained: readonly AnalysisChangedFile[],
  model: ReadingModel,
): ReadonlyMap<string, string | null> {
  const map = new Map<string, string | null>();
  for (const file of unexplained) {
    const limitations = model.limitations.filter(
      (limitation) =>
        (limitation.kind === "fileNotRead" ||
          limitation.kind === "fileNotQuoted") &&
        (limitation.path === file.path ||
          (file.previousPath !== null &&
            limitation.path === file.previousPath)),
    );
    const group: GroupKey = file.withheld
      ? "withheld"
      : limitations.some((l) => l.kind === "fileNotRead")
        ? "notRead"
        : limitations.some((l) => l.kind === "fileNotQuoted")
          ? "notQuoted"
          : "notCited";
    map.set(file.path, computeUnexplainedDetail(file, limitations, group));
  }
  return map;
}

function projectChangedFiles(
  changedFiles: readonly AnalysisChangedFile[],
  model: ReadingModel,
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
  unexplainedDetails: ReadonlyMap<string, string | null>,
): readonly OverviewChangedFile[] {
  return keyByOccurrence(changedFiles, (file) => file.path).map(
    ({ key, value: file }) => {
      const explainingAreas: readonly OverviewChangedFileArea[] =
        model.areas.flatMap((area, index) => {
          const evidence = listAreaEvidence(area, evidenceByNodeId);
          const cites = evidence.some(
            (item) =>
              (item.side === "after" && item.path === file.path) ||
              (item.side === "before" &&
                item.path === (file.previousPath ?? file.path)),
          );
          if (!cites) return [];
          return [{ id: area.id, number: index + 1, title: area.title }];
        });

      const firstArea = explainingAreas[0];

      return {
        key,
        path: file.path,
        previousPath: file.previousPath,
        status: file.status,
        withheld: file.withheld,
        explainingAreas,
        detail:
          firstArea !== undefined
            ? null
            : (unexplainedDetails.get(file.path) ?? null),
        targetDestination:
          firstArea !== undefined
            ? { kind: "area", areaId: firstArea.id }
            : { kind: "unexplainedFiles" },
      };
    },
  );
}
