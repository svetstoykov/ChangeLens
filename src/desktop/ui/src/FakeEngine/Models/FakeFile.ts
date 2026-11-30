import type { AnalysisFileStatus } from "../../Analysis/Models/AnalysisFileStatus";
import type { AnalysisLineRange } from "../../Analysis/Models/AnalysisLineRange";
import type { FakeFileSide } from "./FakeFileSide";

/**
 * One file of the fake run. A file with `status` "unchanged" is a cited
 * context file: it is readable but absent from the changed-file list.
 */
export interface FakeFile {
  readonly path: string;
  readonly previousPath: string | null;
  readonly status: AnalysisFileStatus;
  readonly withheld: boolean;
  readonly before: FakeFileSide;
  readonly after: FakeFileSide;
  readonly changedLines: readonly AnalysisLineRange[];
}
