import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { EvidenceQuote } from "../Models/EvidenceQuote";

/** Returns the quotes the Evidence tab shows for a focus, in their original order. */
export function selectFocusedQuotes(
  quotes: readonly EvidenceQuote[],
  focus: EvidenceFocus,
): readonly EvidenceQuote[] {
  switch (focus.kind) {
    case "all":
      return quotes;
    case "file":
      return quotes.filter((quote) => quote.evidence.path === focus.path);
    case "claim":
      return quotes
        .filter(
          (quote) =>
            quote.claimIds.includes(focus.claimId) &&
            (focus.nodeId === undefined || quote.key === focus.nodeId),
        )
        .map((quote) => ({
          ...quote,
          focus: quote.focusByClaimId.get(focus.claimId) ?? [],
        }));
    case "nodes":
      return quotes.filter((quote) => focus.nodeIds.includes(quote.key));
  }
}
