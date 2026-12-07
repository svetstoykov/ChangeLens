export type OverviewAreaTestState =
  "linked" | "none" | "unsupported" | "unknown";

/** The static test evidence one area card reports. */
export interface OverviewAreaTests {
  readonly state: OverviewAreaTestState;
  readonly fileCount: number;
  readonly caseCount: number;
}
