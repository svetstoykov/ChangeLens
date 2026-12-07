import type { KeyedItem } from "./KeyedItem";
import type { FindingGroups } from "./FindingGroups";
import type { OverviewAreaCard } from "./OverviewAreaCard";
import type { OverviewChecks } from "./OverviewChecks";
import type { OverviewCoverage } from "./OverviewCoverage";
import type { OverviewOutcome } from "./OverviewOutcome";
import type { OverviewStructural } from "./OverviewStructural";
import type { OverviewThesis } from "./OverviewThesis";
import type { SeverityCounts } from "./SeverityCounts";
import type { TriageFinding } from "./TriageFinding";

export interface ReviewOverview {
  readonly thesis: OverviewThesis | null;
  readonly outcome: OverviewOutcome;
  readonly severityCounts: SeverityCounts | null;
  readonly triage: readonly TriageFinding[];
  readonly coverage: OverviewCoverage;
  readonly uncommittedNotices: readonly KeyedItem<string>[];
  readonly areaCards: readonly OverviewAreaCard[];
  readonly structural: OverviewStructural;
  readonly findingGroups: FindingGroups;
  readonly acrossTheChangeCounts: SeverityCounts | null;
  readonly checks: OverviewChecks;
}
