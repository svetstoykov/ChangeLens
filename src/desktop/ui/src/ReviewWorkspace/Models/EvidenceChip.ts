import type { EvidenceFocus } from "./EvidenceFocus";

/** A compact citation chip such as `File.cs:42`; `title` carries the full path and line range, and `focus` targets that specific cited node. */
export interface EvidenceChip {
  readonly key: string;
  readonly fileName: string;
  readonly line: number;
  readonly title: string;
  readonly focus: EvidenceFocus;
}
