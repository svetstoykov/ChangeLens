import type { editor } from "monaco-editor/editor.js";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";

/** The Monaco editor API surfaced by `monaco-editor/editor.js` without any feature workers beyond the editor worker. */
export type MonacoApi = typeof import("monaco-editor/editor.js");

/** The loaded Monaco API plus the per-run model cache and theme sync owned by the review workspace. */
export interface MonacoRuntime {
  readonly monaco: MonacoApi;
  getOrCreateModel(
    runId: string,
    side: ReadingSide,
    path: string,
    text: string,
  ): editor.ITextModel;
  disposeRunModels(runId: string): void;
  disposeAllModels(): void;
  syncTheme(): void;
}
