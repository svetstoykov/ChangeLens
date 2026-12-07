import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";
import type { EvidenceFocus } from "./EvidenceFocus";

/** A one-based line range within one side of a frozen file. */
export interface CodeMarkerLineRange {
  readonly startLine: number;
  readonly endLine: number;
}

/** A pin the code view places on one side of a frozen file: a numbered claim, or a finding with a severity. */
export type CodeMarker =
  | {
      readonly id: string;
      readonly kind: "claim";
      readonly number: number;
      readonly entryKey: string;
      readonly path: string;
      readonly side: ReadingSide;
      readonly startLine: number;
      readonly endLine: number;
      readonly focusRanges: readonly CodeMarkerLineRange[];
      readonly title: string;
      readonly focus: EvidenceFocus;
      readonly symbolLabel: string | null;
      readonly symbolStartLine: number | null;
    }
  | {
      readonly id: string;
      readonly kind: "finding";
      readonly findingId: string;
      readonly severity: ReadingFindingSeverity;
      readonly path: string;
      readonly side: ReadingSide;
      readonly startLine: number;
      readonly endLine: number;
      readonly focusRanges: readonly CodeMarkerLineRange[];
      readonly title: string;
      readonly focus: EvidenceFocus;
      readonly symbolLabel: string | null;
      readonly symbolStartLine: number | null;
    };
