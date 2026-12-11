import EditorWorker from "monaco-editor/editor/editor.worker.js?worker";
import * as monaco from "monaco-editor/editor.js";
import "monaco-editor/editor/browser/coreCommands.js";
import "monaco-editor/features/codeEditor/register.js";
import "monaco-editor/features/diffEditor/register.js";
import "monaco-editor/features/codicon/register.js";
import "monaco-editor/features/folding/register.js";
import "monaco-editor/features/find/register.js";
import "monaco-editor/features/clipboard/register.js";
import "monaco-editor/features/bracketMatching/register.js";
import "monaco-editor/features/wordHighlighter/register.js";
import "monaco-editor/features/contextmenu/register.js";
import "monaco-editor/features/links/register.js";
import "monaco-editor/languages/definitions/bat/register.js";
import "monaco-editor/languages/definitions/bicep/register.js";
import "monaco-editor/languages/definitions/cpp/register.js";
import "monaco-editor/languages/definitions/csharp/register.js";
import "monaco-editor/languages/definitions/css/register.js";
import "monaco-editor/languages/definitions/dart/register.js";
import "monaco-editor/languages/definitions/dockerfile/register.js";
import "monaco-editor/languages/definitions/fsharp/register.js";
import "monaco-editor/languages/definitions/go/register.js";
import "monaco-editor/languages/definitions/graphql/register.js";
import "monaco-editor/languages/definitions/hcl/register.js";
import "monaco-editor/languages/definitions/html/register.js";
import "monaco-editor/languages/definitions/ini/register.js";
import "monaco-editor/languages/definitions/java/register.js";
import "monaco-editor/languages/definitions/javascript/register.js";
import "monaco-editor/languages/definitions/kotlin/register.js";
import "monaco-editor/languages/definitions/less/register.js";
import "monaco-editor/languages/definitions/markdown/register.js";
import "monaco-editor/languages/definitions/php/register.js";
import "monaco-editor/languages/definitions/powershell/register.js";
import "monaco-editor/languages/definitions/protobuf/register.js";
import "monaco-editor/languages/definitions/python/register.js";
import "monaco-editor/languages/definitions/razor/register.js";
import "monaco-editor/languages/definitions/ruby/register.js";
import "monaco-editor/languages/definitions/rust/register.js";
import "monaco-editor/languages/definitions/scala/register.js";
import "monaco-editor/languages/definitions/scss/register.js";
import "monaco-editor/languages/definitions/shell/register.js";
import "monaco-editor/languages/definitions/sql/register.js";
import "monaco-editor/languages/definitions/swift/register.js";
import "monaco-editor/languages/definitions/typescript/register.js";
import "monaco-editor/languages/definitions/xml/register.js";
import "monaco-editor/languages/definitions/yaml/register.js";
import type { MonacoRuntime } from "../Models/MonacoRuntime";
import { createMonacoModelStore } from "./monacoModels";
import { setupMonacoThemes } from "./monacoThemes";

(
  self as typeof globalThis & {
    MonacoEnvironment?: { getWorker: () => Worker };
  }
).MonacoEnvironment = { getWorker: () => new EditorWorker() };

const jsonMonarchLanguage: monaco.languages.IMonarchLanguage = {
  defaultToken: "",
  ignoreCase: false,
  brackets: [
    { open: "{", close: "}", token: "delimiter.bracket" },
    { open: "[", close: "]", token: "delimiter.bracket" },
  ],
  tokenizer: {
    root: [
      [/"(?:[^"\\]|\\(?:["\\/bfnrt]|u[0-9a-fA-F]{4}))*"\s*(?=:)/, "string.key"],
      [/"(?:[^"\\]|\\(?:["\\/bfnrt]|u[0-9a-fA-F]{4}))*"/, "string"],
      [/-?\d+(?:\.\d+)?(?:[eE][-+]?\d+)?/, "number"],
      [/\b(?:true|false|null)\b/, "keyword"],
      [/[{}[\]]/, "@brackets"],
      [/:/, "delimiter"],
    ],
  },
};

monaco.languages.register({
  id: "json",
  extensions: [".json", ".jsonc"],
});
monaco.languages.setMonarchTokensProvider("json", jsonMonarchLanguage);

/** Creates the shared Monaco runtime: worker, registered languages and features, themes, and the per-run model cache. */
export function createMonacoRuntime(): MonacoRuntime {
  const syncThemes = setupMonacoThemes(monaco);
  const modelStore = createMonacoModelStore(monaco);
  syncThemes();

  return {
    monaco,
    getOrCreateModel: modelStore.getOrCreateModel,
    disposeRunModels: modelStore.disposeRunModels,
    disposeAllModels: modelStore.disposeAllModels,
    syncTheme: syncThemes,
  };
}
