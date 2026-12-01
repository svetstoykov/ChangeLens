import type { OverviewCoverageFile } from "./OverviewCoverageFile";

export interface OverviewCoverageGroup {
  readonly key: "withheld" | "notRead" | "notQuoted" | "notCited";
  readonly label: string;
  readonly files: readonly OverviewCoverageFile[];
}
