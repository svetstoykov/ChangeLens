import type { ActionError } from "../../Actions/Models/ActionError";
import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";

export type RunChangedFilesState =
  | { readonly kind: "loading" }
  | { readonly kind: "loaded"; readonly files: readonly AnalysisChangedFile[] }
  | { readonly kind: "failed"; readonly error: ActionError };
