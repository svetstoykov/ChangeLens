import type { ReviewDestination } from "./ReviewDestination";

/** The open destination and the finding to scroll to in it, when a findings row opened it. */
export interface ReviewNavigation {
  readonly destination: ReviewDestination;
  readonly findingId: string | null;
}
