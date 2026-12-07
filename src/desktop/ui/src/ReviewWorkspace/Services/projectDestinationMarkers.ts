import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { ReadingFocusRange } from "../../Analysis/Models/ReadingFocusRange";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import type { CodeMarker, CodeMarkerLineRange } from "../Models/CodeMarker";
import type { DestinationContent } from "../Models/DestinationContent";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { RailFile } from "../Models/RailFile";
import {
  buildCitationSymbolIndex,
  symbolForCitation,
} from "./buildCitationSymbolIndex";
import { resolveCanonicalFile } from "./resolveCanonicalFile";

function toFocusRanges(
  focus: readonly ReadingFocusRange[],
  startLine: number,
  endLine: number,
): readonly CodeMarkerLineRange[] {
  if (focus.length === 0) {
    return [{ startLine, endLine }];
  }
  return focus.map((range) => ({
    startLine: range.startLine,
    endLine: range.endLine,
  }));
}

/**
 * Builds the set of code markers for a projected destination so the Monaco
 * code view can display margin decorations (gutter + inline).
 */
export function projectDestinationMarkers(
  content: DestinationContent,
  model: ReadingModel,
  changedFiles: readonly AnalysisChangedFile[] | null,
): readonly CodeMarker[] {
  const markers: CodeMarker[] = [];
  const symbolIndex = buildCitationSymbolIndex(model);

  for (const entry of content.entries) {
    const entryFocus = entry.focus;
    if (entryFocus.kind === "claim") {
      const citations = model.citations.filter(
        (citation) => citation.claimId === entryFocus.claimId,
      );
      for (const [index, citation] of citations.entries()) {
        const resolved = resolveCanonicalFile(
          citation.path,
          citation.side,
          changedFiles,
        );
        const path = resolved?.path ?? citation.path;
        const focusRanges = toFocusRanges(
          citation.focus,
          citation.startLine,
          citation.endLine,
        );
        const symbol = symbolForCitation(
          symbolIndex,
          entryFocus.claimId,
          citation.nodeId,
        );
        markers.push({
          id: `claim:${entry.key}:${citation.nodeId}:${index}`,
          kind: "claim",
          number: entry.number,
          entryKey: entry.key,
          path,
          side: citation.side,
          startLine: citation.startLine,
          endLine: citation.endLine,
          focusRanges,
          title: entry.text,
          focus: {
            kind: "claim",
            claimId: entryFocus.claimId,
            nodeId: citation.nodeId,
          },
          symbolLabel: symbol?.label ?? null,
          symbolStartLine: symbol?.startLine ?? null,
        });
      }
      continue;
    }

    if (entryFocus.kind === "nodes") {
      for (const [index, nodeId] of entryFocus.nodeIds.entries()) {
        const evidence = model.evidence.find((item) => item.nodeId === nodeId);
        if (evidence === undefined) continue;
        const resolved = resolveCanonicalFile(
          evidence.path,
          evidence.side,
          changedFiles,
        );
        const path = resolved?.path ?? evidence.path;
        const nodeSymbols = model.citations.flatMap((citation) =>
          citation.nodeId === nodeId
            ? [
                symbolForCitation(
                  symbolIndex,
                  citation.claimId,
                  citation.nodeId,
                ),
              ]
            : [],
        );
        const symbol = nodeSymbols.find((item) => item !== null) ?? null;
        markers.push({
          id: `nodes:${entry.key}:${nodeId}:${index}`,
          kind: "claim",
          number: entry.number,
          entryKey: entry.key,
          path,
          side: evidence.side,
          startLine: evidence.startLine,
          endLine: evidence.endLine,
          focusRanges: [
            { startLine: evidence.startLine, endLine: evidence.endLine },
          ],
          title: entry.text,
          focus: {
            kind: "nodes",
            key: `${entry.key}:${nodeId}`,
            label: entry.text,
            nodeIds: [nodeId],
          },
          symbolLabel: symbol?.label ?? null,
          symbolStartLine: symbol?.startLine ?? null,
        });
      }
    }
  }

  for (const finding of content.findings) {
    const claimId = `${findingClaimIdPrefix}${finding.id}`;
    const citations = model.citations.filter(
      (citation) => citation.claimId === claimId,
    );
    for (const [index, citation] of citations.entries()) {
      const resolved = resolveCanonicalFile(
        citation.path,
        citation.side,
        changedFiles,
      );
      const path = resolved?.path ?? citation.path;
      const focusRanges = toFocusRanges(
        citation.focus,
        citation.startLine,
        citation.endLine,
      );
      const symbol = symbolForCitation(symbolIndex, claimId, citation.nodeId);
      markers.push({
        id: `finding:${finding.id}:${citation.nodeId}:${index}`,
        kind: "finding",
        findingId: finding.id,
        severity: finding.severity,
        path,
        side: citation.side,
        startLine: citation.startLine,
        endLine: citation.endLine,
        focusRanges,
        title: finding.title,
        focus: {
          kind: "claim",
          claimId,
          nodeId: citation.nodeId,
        },
        symbolLabel: symbol?.label ?? null,
        symbolStartLine: symbol?.startLine ?? null,
      });
    }
  }

  return markers;
}

/**
 * Returns the first code marker whose focus matches the given evidence focus,
 * or `null` when no marker corresponds (e.g., `kind: "all"` or `kind: "file"`).
 */
export function resolveMarkerForFocus(
  markers: readonly CodeMarker[],
  focus: EvidenceFocus,
): CodeMarker | null {
  if (focus.kind === "claim") {
    if (focus.nodeId !== undefined) {
      const exact = markers.find(
        (marker) =>
          marker.focus.kind === "claim" &&
          marker.focus.claimId === focus.claimId &&
          marker.focus.nodeId === focus.nodeId,
      );
      if (exact !== undefined) return exact;
    }
    const byClaim = markers.filter(
      (marker) =>
        marker.focus.kind === "claim" && marker.focus.claimId === focus.claimId,
    );
    if (byClaim.length === 0) return null;
    const withSymbol = byClaim.find(
      (marker) => marker.symbolStartLine !== null,
    );
    if (withSymbol !== undefined) return withSymbol;
    const withRanges = byClaim.find((marker) => marker.focusRanges.length > 0);
    return withRanges ?? byClaim[0] ?? null;
  }

  if (focus.kind === "nodes") {
    const matched = markers.filter(
      (marker) =>
        marker.kind === "claim" &&
        marker.focus.kind === "nodes" &&
        marker.focus.nodeIds.some((id) => focus.nodeIds.includes(id)),
    );
    if (matched.length === 0) return null;
    const entryKeyPrefix = `${focus.key}:`;
    const byPrefix = matched.find(
      (marker) =>
        marker.focus.kind === "nodes" &&
        marker.focus.key.startsWith(entryKeyPrefix),
    );
    return byPrefix ?? matched[0] ?? null;
  }

  return null;
}

/** Returns the first changed file, or the first file overall, or null. */
export function findDefaultDestinationFile(
  files: readonly RailFile[],
): RailFile | null {
  return files.find((file) => file.changed) ?? files[0] ?? null;
}
