import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReviewOverview } from "../Models/ReviewOverview";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import { listUnexplainedRelatedTests } from "./projectStructuralSummary";

/** Lists the rail's workspace destinations in rail order: areas, then Across the change and Unexplained files when present. */
export function listRailDestinations(
  model: ReadingModel,
  overview: ReviewOverview,
): readonly WorkspaceDestination[] {
  const destinations: WorkspaceDestination[] = model.areas.map((area) => ({
    kind: "area",
    areaId: area.id,
  }));
  if (overview.acrossTheChangeCounts !== null) {
    destinations.push({ kind: "acrossTheChange" });
  }
  const unexplained = overview.coverage.unexplained;
  if (
    (unexplained !== null &&
      unexplained.some((group) => group.files.length > 0)) ||
    listUnexplainedRelatedTests(model.structural).length > 0
  ) {
    destinations.push({ kind: "unexplainedFiles" });
  }
  return destinations;
}
