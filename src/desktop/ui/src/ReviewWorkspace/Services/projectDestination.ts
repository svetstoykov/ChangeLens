import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { DestinationContent } from "../Models/DestinationContent";
import type { ReviewOverview } from "../Models/ReviewOverview";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";

/** Projects a workspace destination into what it renders; `null` when the destination names an area the model does not have. */
export function projectDestination(
  destination: WorkspaceDestination,
  model: ReadingModel,
  overview: ReviewOverview,
  quoteIndex: ClaimQuoteIndex,
): DestinationContent | null {
  void destination;
  void model;
  void overview;
  void quoteIndex;
  throw new Error("Not implemented.");
}
