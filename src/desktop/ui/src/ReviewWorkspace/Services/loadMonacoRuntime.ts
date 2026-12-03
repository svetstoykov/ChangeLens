import type { MonacoRuntime } from "../Models/MonacoRuntime";

let runtimePromise: Promise<MonacoRuntime> | null = null;
let loadedRuntime: MonacoRuntime | null = null;

/**
 * Loads the Monaco runtime on first use so Vite emits Monaco as its own lazy
 * chunk. A failed load clears the memoized promise so a retry re-imports.
 */
export function loadMonacoRuntime(): Promise<MonacoRuntime> {
  if (runtimePromise === null) {
    runtimePromise = import("./monacoRuntime").then((module) => {
      const runtime = module.createMonacoRuntime();
      loadedRuntime = runtime;
      return runtime;
    });
    runtimePromise.catch(() => {
      runtimePromise = null;
    });
  }
  return runtimePromise;
}

/** Disposes one run's cached models, but only when the Monaco runtime is already loaded; it never triggers a lazy load. */
export function disposeRunMonacoModels(runId: string): void {
  loadedRuntime?.disposeRunModels(runId);
}
