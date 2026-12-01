import type { ReadingLimitation } from "../../Analysis/Models/ReadingLimitation";
import type { KeyedItem } from "./KeyedItem";
import type { OverviewOmission } from "./OverviewOmission";
import type { OverviewRemovals } from "./OverviewRemovals";

export interface OverviewChecks {
  readonly summary: string;
  readonly checkerNotRun: boolean;
  readonly buildAndTestsNotRun: boolean;
  readonly reviewState: string;
  readonly notes: readonly KeyedItem<string>[];
  readonly limitations: readonly KeyedItem<ReadingLimitation>[];
  readonly omissions: readonly KeyedItem<OverviewOmission>[];
  readonly removals: OverviewRemovals | null;
}
