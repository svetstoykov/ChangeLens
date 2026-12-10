import type { EvidenceFocus } from "./EvidenceFocus";

/** One chip of an area's flow strip. `endpoints` names a relationship's participants. */
export interface FlowChip {
  readonly key: string;
  readonly label: string;
  readonly endpoints: { readonly from: string; readonly to: string } | null;
  readonly symbolLabel: string | null;
  readonly focus: EvidenceFocus;
}
