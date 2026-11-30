import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";

export interface FindingGroups {
  readonly byAreaId: ReadonlyMap<string, readonly ReadingFinding[]>;
  readonly acrossTheChange: readonly ReadingFinding[];
}
