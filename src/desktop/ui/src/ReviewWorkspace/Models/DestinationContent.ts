import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { EvidenceQuote } from "./EvidenceQuote";
import type { ExplanationEntry } from "./ExplanationEntry";
import type { FlowChip } from "./FlowChip";
import type { RailFile } from "./RailFile";
import type { UnexplainedOmission } from "./UnexplainedOmission";

/** Everything a workspace destination renders: header, flow strip, rail files, explanation entries, findings, omissions, and evidence quotes. */
export interface DestinationContent {
  readonly context: string;
  readonly title: string;
  readonly summary: string | null;
  readonly chips: readonly FlowChip[];
  readonly files: readonly RailFile[];
  readonly entries: readonly ExplanationEntry[];
  readonly findings: readonly ReadingFinding[];
  readonly omissions: readonly UnexplainedOmission[];
  readonly quotes: readonly EvidenceQuote[];
  readonly checkerRan: boolean;
}
