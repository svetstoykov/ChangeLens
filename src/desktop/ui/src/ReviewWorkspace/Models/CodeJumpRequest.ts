import type { CodeMarker } from "./CodeMarker";

/** A request to scroll one marker's file into view and reveal its focus range; `sequence` makes each request one-shot. */
export interface CodeJumpRequest {
  readonly sequence: number;
  readonly marker: CodeMarker;
}
