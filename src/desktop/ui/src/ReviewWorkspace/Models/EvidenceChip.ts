/** A compact citation chip such as `File.cs:42`; `title` carries the full path and line range. */
export interface EvidenceChip {
  readonly key: string;
  readonly label: string;
  readonly title: string;
}
