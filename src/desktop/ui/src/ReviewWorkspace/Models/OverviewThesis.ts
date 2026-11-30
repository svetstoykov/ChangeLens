import type { ReadingStatement } from "../../Analysis/Models/ReadingStatement";
import type { ThesisOrigin } from "./ThesisOrigin";

export interface OverviewThesis {
  readonly statement: ReadingStatement;
  readonly origin: ThesisOrigin;
}
