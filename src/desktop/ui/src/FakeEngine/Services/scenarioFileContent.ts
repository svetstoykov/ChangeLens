import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisFileContent } from "../../Analysis/Models/AnalysisFileContent";
import type { AnalysisFileStatus } from "../../Analysis/Models/AnalysisFileStatus";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";

function placeSnippets(snippets: readonly ReadingEvidence[]): string {
  const lines: string[] = [];
  for (const snippet of snippets) {
    snippet.text.split("\n").forEach((line, offset) => {
      const index = snippet.startLine - 1 + offset;
      while (lines.length <= index) lines.push("");
      lines[index] = line;
    });
  }
  return lines.join("\n");
}

/**
 * Builds file content for a scenario run from the evidence the model quotes:
 * each snippet sits at its own line numbers and the other lines are blank.
 * Returns null when the path is neither a changed file nor cited evidence.
 */
export function composeScenarioFileContent(
  model: ReadingModel,
  changedFiles: readonly AnalysisChangedFile[],
  path: string,
  side: ReadingSide,
): AnalysisFileContent | null {
  const changed = changedFiles.find(
    (file) =>
      file.path === path || (side === "before" && file.previousPath === path),
  );
  const cited = model.evidence.filter((item) => item.path === path);
  if (changed === undefined && cited.length === 0) return null;

  const status: AnalysisFileStatus = changed?.status ?? "unchanged";
  const isAbsent =
    side === "before" ? status === "added" : status === "deleted";
  const isWithheld = changed?.withheld === true;
  const pathLimitations = model.limitations.filter(
    (limitation) =>
      limitation.kind === "fileNotRead" &&
      (limitation.path === path || limitation.path === changed?.path),
  );
  const isBinary = pathLimitations.some((limitation) =>
    limitation.detail.toLowerCase().includes("binary"),
  );
  const exceededAnalysisBlobLimit = pathLimitations.some((limitation) =>
    limitation.detail.toLowerCase().includes("blob bound"),
  );
  const snippets = cited.filter((item) => item.side === side);
  const state = isAbsent
    ? "absent"
    : isWithheld
      ? "withheld"
      : isBinary
        ? "binary"
        : "available";
  const text =
    state !== "available"
      ? null
      : snippets.length > 0
        ? placeSnippets(snippets)
        : `// ${path}: no quoted lines were captured for this side.`;
  return {
    path: changed?.path ?? path,
    previousPath: changed?.previousPath ?? null,
    status,
    side,
    state,
    text,
    redactedLineCount: 0,
    changedLines:
      side === "after" && state === "available"
        ? snippets
            .filter((item) => item.isChangedFile)
            .map((item) => ({
              startLine: item.startLine,
              endLine: item.endLine,
            }))
        : null,
    exceededAnalysisBlobLimit,
  };
}
