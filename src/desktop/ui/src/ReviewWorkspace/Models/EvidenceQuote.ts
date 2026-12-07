import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingFocusRange } from "../../Analysis/Models/ReadingFocusRange";
import type { CitationSymbolSummary } from "./CitationSymbolSummary";

/** One evidence node shown in the Evidence tab, with union and per-claim focus ranges and the ids of the claims that cite or name it. */
export interface EvidenceQuote {
  readonly key: string;
  readonly evidence: ReadingEvidence;
  readonly focus: readonly ReadingFocusRange[];
  readonly focusByClaimId: ReadonlyMap<string, readonly ReadingFocusRange[]>;
  readonly claimIds: readonly string[];
  readonly symbols: readonly CitationSymbolSummary[];
}
