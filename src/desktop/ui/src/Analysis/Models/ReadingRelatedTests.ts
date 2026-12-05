import type { ReadingRelatedTestFile } from "./ReadingRelatedTestFile";

export interface ReadingRelatedTests {
  readonly totalLinkedFiles: number;
  readonly totalLinkedCases: number;
  readonly truncated: boolean;
  readonly files: readonly ReadingRelatedTestFile[];
}
