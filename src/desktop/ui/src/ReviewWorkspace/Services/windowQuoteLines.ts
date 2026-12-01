import type { ReadingFocusRange } from "../../Analysis/Models/ReadingFocusRange";
import type { QuoteWindow } from "../Models/QuoteWindow";

const contextLines = 3;
const maxWindowLines = 20;

export function windowQuoteLines(
  text: string,
  startLine: number,
  nodeId: string,
  focus: readonly ReadingFocusRange[],
): QuoteWindow {
  const lines = text.split("\n");
  const lastIndex = lines.length - 1;

  const relevant = focus
    .filter((range) => range.nodeId === nodeId)
    .map((range) => ({
      start: range.startLine - startLine,
      end: range.endLine - startLine,
    }))
    .filter((range) => range.end >= 0 && range.start <= lastIndex);

  let from = 0;
  let to = maxWindowLines - 1;
  if (relevant.length > 0) {
    const focusStart = Math.max(0, Math.min(...relevant.map((r) => r.start)));
    const focusEnd = Math.min(
      lastIndex,
      Math.max(...relevant.map((r) => r.end)),
    );
    from = Math.max(0, focusStart - contextLines);
    to = Math.min(lastIndex, focusEnd + contextLines);
    if (to - from + 1 > maxWindowLines) to = from + maxWindowLines - 1;
  }
  to = Math.min(lastIndex, to);

  return {
    text: lines.slice(from, to + 1).join("\n"),
    startLine: startLine + from,
    endLine: startLine + to,
    totalLines: lines.length,
    isWindowed: to - from + 1 < lines.length,
  };
}
