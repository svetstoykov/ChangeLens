import type { editor } from "monaco-editor/editor.js";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";

interface LineInterval {
  start: number;
  end: number;
}

function clampLine(line: number, totalLines: number): number {
  return Math.min(Math.max(line, 1), Math.max(totalLines, 1));
}

/**
 * Computes whether `[startLine, endLine]` on `side` falls inside an unchanged
 * region that Monaco's `hideUnchangedRegions` collapses: a range is hidden
 * when it is not covered by the hunk context the folding keeps visible. A diff
 * with no changes folds the whole file once it reaches `minimumLineCount`.
 */
export function isRangeHiddenInKeyChanges(
  lineChanges: readonly editor.ILineChange[] | null,
  side: ReadingSide,
  startLine: number,
  endLine: number,
  totalLines: number,
  contextLineCount: number,
  minimumLineCount: number,
): boolean {
  if (lineChanges === null || lineChanges.length === 0) {
    return totalLines >= minimumLineCount;
  }

  const hunkIntervals: LineInterval[] = [];
  for (const change of lineChanges) {
    const hunkStartLineNumber =
      side === "before"
        ? change.originalStartLineNumber
        : change.modifiedStartLineNumber;
    const hunkEndLineNumber =
      side === "before"
        ? change.originalEndLineNumber
        : change.modifiedEndLineNumber;
    const start = Math.max(1, hunkStartLineNumber);
    const end =
      hunkEndLineNumber === 0 ? start : Math.max(start, hunkEndLineNumber);
    const expandedStart = clampLine(start - contextLineCount, totalLines);
    const expandedEnd = clampLine(end + contextLineCount, totalLines);
    hunkIntervals.push({
      start: Math.min(expandedStart, expandedEnd),
      end: Math.max(expandedStart, expandedEnd),
    });
  }

  hunkIntervals.sort((left, right) => left.start - right.start);

  const mergedIntervals: LineInterval[] = [];
  for (const interval of hunkIntervals) {
    const last = mergedIntervals.at(-1);
    if (last !== undefined && interval.start <= last.end + 1) {
      last.start = Math.min(last.start, interval.start);
      last.end = Math.max(last.end, interval.end);
    } else {
      mergedIntervals.push({ start: interval.start, end: interval.end });
    }
  }

  const visibleIntervals: LineInterval[] = [];
  let cursor = 1;
  for (const interval of mergedIntervals) {
    const gapStart = cursor;
    const gapEnd = interval.start - 1;
    if (gapStart <= gapEnd && gapEnd - gapStart + 1 < minimumLineCount) {
      visibleIntervals.push({ start: gapStart, end: gapEnd });
    }
    visibleIntervals.push(interval);
    cursor = Math.max(cursor, interval.end + 1);
  }
  if (cursor <= totalLines && totalLines - cursor + 1 < minimumLineCount) {
    visibleIntervals.push({ start: cursor, end: totalLines });
  }

  const isLineVisible = (lineNumber: number): boolean =>
    visibleIntervals.some(
      (interval) => lineNumber >= interval.start && lineNumber <= interval.end,
    );

  return !isLineVisible(startLine) || !isLineVisible(endLine);
}
