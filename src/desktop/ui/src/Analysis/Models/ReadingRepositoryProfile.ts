import type { ReadingRepositoryEcosystem } from "./ReadingRepositoryEcosystem";

export interface ReadingRepositoryProfile {
  readonly ecosystems: readonly ReadingRepositoryEcosystem[];
  readonly markers: readonly string[];
}
