import type { editor } from "monaco-editor/editor.js";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";
import { monacoUriScheme } from "../Constants/monacoConstants";
import type { MonacoApi } from "../Models/MonacoRuntime";
import { detectMonacoLanguage } from "./monacoLanguage";

/** A per-run cache of `ITextModel`s keyed by URI, so switching files or modes never rebuilds frozen text. */
export interface MonacoModelStore {
  getOrCreateModel(
    runId: string,
    side: ReadingSide,
    path: string,
    text: string,
  ): editor.ITextModel;
  disposeRunModels(runId: string): void;
  disposeAllModels(): void;
}

function buildModelUri(runId: string, side: ReadingSide, path: string): string {
  const encodedRunId = encodeURIComponent(runId);
  const encodedPath = path.split("/").map(encodeURIComponent).join("/");
  return `${monacoUriScheme}://${encodedRunId}/${side}/${encodedPath}`;
}

export function createMonacoModelStore(monaco: MonacoApi): MonacoModelStore {
  const modelsByRunId = new Map<string, Map<string, editor.ITextModel>>();

  function getOrCreateModel(
    runId: string,
    side: ReadingSide,
    path: string,
    text: string,
  ): editor.ITextModel {
    const uri = monaco.Uri.parse(buildModelUri(runId, side, path));
    const cacheKey = uri.toString();
    let runModels = modelsByRunId.get(runId);
    if (runModels === undefined) {
      runModels = new Map<string, editor.ITextModel>();
      modelsByRunId.set(runId, runModels);
    }

    const existing = monaco.editor.getModel(uri);
    if (existing !== null && !existing.isDisposed()) {
      runModels.set(cacheKey, existing);
      if (existing.getValue() !== text) {
        existing.setValue(text);
      }
      const languageId = detectMonacoLanguage(path);
      if (existing.getLanguageId() !== languageId) {
        monaco.editor.setModelLanguage(existing, languageId);
      }
      return existing;
    }

    runModels.delete(cacheKey);
    const model = monaco.editor.createModel(
      text,
      detectMonacoLanguage(path),
      uri,
    );
    runModels.set(cacheKey, model);
    return model;
  }

  function disposeRunModels(runId: string): void {
    const runModels = modelsByRunId.get(runId);
    if (runModels === undefined) {
      return;
    }
    for (const model of runModels.values()) {
      if (!model.isDisposed()) {
        model.dispose();
      }
    }
    modelsByRunId.delete(runId);
  }

  function disposeAllModels(): void {
    for (const runModels of modelsByRunId.values()) {
      for (const model of runModels.values()) {
        if (!model.isDisposed()) {
          model.dispose();
        }
      }
    }
    modelsByRunId.clear();
  }

  return {
    getOrCreateModel,
    disposeRunModels,
    disposeAllModels,
  };
}
