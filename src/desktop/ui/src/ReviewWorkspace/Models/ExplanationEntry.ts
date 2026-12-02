import type { ClaimTrustLabel } from "./ClaimTrustLabel";
import type { EvidenceChip } from "./EvidenceChip";
import type { EvidenceFocus } from "./EvidenceFocus";

/** One numbered entry of the explanation panel, in reading order: a step, relationship, purpose, or participant. */
export interface ExplanationEntry {
  readonly key: string;
  readonly number: number;
  readonly text: string;
  readonly detail: string | null;
  readonly trustLabel: ClaimTrustLabel;
  readonly focus: EvidenceFocus;
  readonly chips: readonly EvidenceChip[];
}
