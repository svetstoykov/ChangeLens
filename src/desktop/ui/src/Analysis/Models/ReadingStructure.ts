import type { ReadingCitationSymbol } from "./ReadingCitationSymbol";
import type { ReadingRelatedTests } from "./ReadingRelatedTests";
import type { ReadingRepositoryProfile } from "./ReadingRepositoryProfile";
import type { ReadingStructureStatus } from "./ReadingStructureStatus";

export interface ReadingStructure {
  readonly status: ReadingStructureStatus;
  readonly unsupportedChangedFileCount: number;
  readonly repositoryProfile: ReadingRepositoryProfile;
  readonly citationSymbols: readonly ReadingCitationSymbol[];
  readonly relatedTests: ReadingRelatedTests;
}
