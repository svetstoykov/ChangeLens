import type { ActionError } from "../../Actions/Models/ActionError";
import type { AnalysisFileContent } from "../../Analysis/Models/AnalysisFileContent";

/** The frozen text of a file pair: still loading, failed to load, or loaded with a before and after side. */
export type FilePairContent =
  | { readonly kind: "loading" }
  | { readonly kind: "failed"; readonly error: ActionError }
  | {
      readonly kind: "loaded";
      readonly before: AnalysisFileContent | null;
      readonly after: AnalysisFileContent | null;
    };
