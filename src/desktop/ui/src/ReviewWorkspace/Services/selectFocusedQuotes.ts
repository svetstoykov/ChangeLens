import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { EvidenceQuote } from "../Models/EvidenceQuote";

/** Returns the quotes the Evidence tab shows for a focus, in their original order. */
export function selectFocusedQuotes(
  quotes: readonly EvidenceQuote[],
  focus: EvidenceFocus,
): readonly EvidenceQuote[] {
  void quotes;
  void focus;
  throw new Error("Not implemented.");
}
