import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingFocusRange } from "../../Analysis/Models/ReadingFocusRange";

/** One evidence node shown in the Evidence tab, with the focus ranges and claim ids of every citation that quotes it. */
export interface EvidenceQuote {
  readonly key: string;
  readonly evidence: ReadingEvidence;
  readonly focus: readonly ReadingFocusRange[];
  readonly claimIds: readonly string[];
}
