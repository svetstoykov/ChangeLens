import type { ReadingStructureStatus } from "../../Analysis/Models/ReadingStructureStatus";

/** The run-level structural evidence the overview, checks panel, and area cards share. */
export interface OverviewStructural {
  readonly status: ReadingStructureStatus;
  readonly stackLabel: string | null;
  readonly unsupportedChangedFileCount: number;
  readonly relatedTestFileCount: number;
  readonly relatedTestCaseCount: number;
  readonly relatedTestsTruncated: boolean;
  readonly citationSymbolCount: number;
}
