import type { ReadingCitation } from "../../Analysis/Models/ReadingCitation";
import type { ReadingCitationSymbol } from "../../Analysis/Models/ReadingCitationSymbol";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { CitationSymbolIndex } from "../Models/CitationSymbolIndex";
import type { CitationSymbolSummary } from "../Models/CitationSymbolSummary";

/** Formats a citation symbol as `Container.Name`, or just `Name` when it has no container. */
export function formatCitationSymbol(symbol: ReadingCitationSymbol): string {
  return symbol.containerName === null
    ? symbol.name
    : `${symbol.containerName}.${symbol.name}`;
}

function keyOf(claimId: string, nodeId: string): string {
  return `${claimId}\u0000${nodeId}`;
}

function citationKey(citation: ReadingCitation): string {
  return keyOf(citation.claimId, citation.nodeId);
}

/**
 * Joins the reading model's citation symbols to their citations, so the UI can
 * show a clean symbol label and jump to the symbol the citation resolved.
 */
export function buildCitationSymbolIndex(
  model: ReadingModel,
): CitationSymbolIndex {
  const citationsByKey = new Map<string, ReadingCitation>();
  for (const citation of model.citations) {
    const key = citationKey(citation);
    if (!citationsByKey.has(key)) {
      citationsByKey.set(key, citation);
    }
  }

  const byCitation = new Map<string, CitationSymbolSummary>();
  const byClaim = new Map<string, CitationSymbolSummary>();
  const byNode = new Map<string, CitationSymbolSummary>();
  for (const symbol of model.structural.citationSymbols) {
    const citation = citationsByKey.get(keyOf(symbol.claimId, symbol.nodeId));
    if (citation === undefined) continue;
    const summary: CitationSymbolSummary = {
      claimId: symbol.claimId,
      nodeId: symbol.nodeId,
      label: formatCitationSymbol(symbol),
      path: citation.path,
      side: citation.side,
      startLine: symbol.startLine,
      endLine: symbol.endLine,
    };
    byCitation.set(keyOf(symbol.claimId, symbol.nodeId), summary);
    if (!byClaim.has(symbol.claimId)) {
      byClaim.set(symbol.claimId, summary);
    }
    if (!byNode.has(symbol.nodeId)) {
      byNode.set(symbol.nodeId, summary);
    }
  }

  return { byCitation, byClaim, byNode };
}

/** Returns the label of the first symbol cited by the given claim, or null when it has none. */
export function symbolLabelForClaim(
  index: CitationSymbolIndex,
  claimId: string,
): string | null {
  return index.byClaim.get(claimId)?.label ?? null;
}

/** Returns the label of the first symbol on any of the given evidence nodes. */
export function symbolLabelForNodes(
  index: CitationSymbolIndex,
  nodeIds: readonly string[],
): string | null {
  for (const nodeId of nodeIds) {
    const symbol = index.byNode.get(nodeId);
    if (symbol !== undefined) return symbol.label;
  }
  return null;
}

/** Returns the symbol for one citation, or null when the citation did not resolve one. */
export function symbolForCitation(
  index: CitationSymbolIndex,
  claimId: string,
  nodeId: string,
): CitationSymbolSummary | null {
  return index.byCitation.get(keyOf(claimId, nodeId)) ?? null;
}
