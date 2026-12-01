import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { OverviewThesis } from "../Models/OverviewThesis";

export function projectThesis(
  model: ReadingModel,
  changeContextProvided: boolean,
): OverviewThesis | null {
  if (model.thesis === null) return null;
  return {
    statement: model.thesis,
    origin: changeContextProvided ? "developerContext" : "inferred",
  };
}
