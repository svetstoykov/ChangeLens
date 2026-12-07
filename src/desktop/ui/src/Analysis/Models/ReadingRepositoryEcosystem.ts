export interface ReadingRepositoryEcosystem {
  readonly name: string;
  readonly runtimes: readonly string[];
  readonly manifestPaths: readonly string[];
  readonly frameworks: readonly string[];
  readonly testFrameworks: readonly string[];
  readonly notablePackages: readonly string[];
}
