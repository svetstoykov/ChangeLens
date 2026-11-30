import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ClaimQuote } from "../Models/ClaimQuote";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";

/** Groups the cited quotes of a reading model by claim id, resolving each citation's evidence once. */
export function buildClaimQuoteIndex(model: ReadingModel): ClaimQuoteIndex {
  const evidenceByNodeId = new Map(
    model.evidence.map((item) => [item.nodeId, item] as const),
  );
  const index = new Map<string, ClaimQuote[]>();
  for (const citation of model.citations) {
    const evidence = evidenceByNodeId.get(citation.nodeId);
    if (evidence === undefined) continue;
    const quotes = index.get(citation.claimId) ?? [];
    quotes.push({
      key: `${citation.claimId}#${quotes.length + 1}`,
      citation,
      evidence,
    });
    index.set(citation.claimId, quotes);
  }
  return index;
}
