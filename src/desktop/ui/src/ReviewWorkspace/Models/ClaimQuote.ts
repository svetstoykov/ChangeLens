import type { ReadingCitation } from "../../Analysis/Models/ReadingCitation";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";

export interface ClaimQuote {
  readonly key: string;
  readonly citation: ReadingCitation;
  readonly evidence: ReadingEvidence;
}
