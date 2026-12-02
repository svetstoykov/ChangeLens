import type { ReviewDestination } from "./ReviewDestination";

/** A review destination other than the overview: one that opens the rail files, flow strip, explanation panel, and centre tabs. */
export type WorkspaceDestination = Exclude<
  ReviewDestination,
  { readonly kind: "overview" }
>;
