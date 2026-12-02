import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReviewOverview } from "../Models/ReviewOverview";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";

/** Lists the rail's workspace destinations in rail order: areas, then Across the change and Unexplained files when present. */
export function listRailDestinations(
  model: ReadingModel,
  overview: ReviewOverview,
): readonly WorkspaceDestination[] {
  void model;
  void overview;
  throw new Error("Not implemented.");
}
