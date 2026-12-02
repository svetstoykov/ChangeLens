import type { ReviewDestination } from "../Models/ReviewDestination";

/** Returns a stable string key for a destination, such as `area:area-3`. */
export function destinationKey(destination: ReviewDestination): string {
  void destination;
  throw new Error("Not implemented.");
}
