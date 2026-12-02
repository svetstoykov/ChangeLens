import type { ReviewDestination } from "../Models/ReviewDestination";

/** Returns a stable string key for a destination, such as `area:area-3`. */
export function destinationKey(destination: ReviewDestination): string {
  switch (destination.kind) {
    case "overview":
      return "overview";
    case "area":
      return `area:${destination.areaId}`;
    case "acrossTheChange":
      return "acrossTheChange";
    case "unexplainedFiles":
      return "unexplainedFiles";
  }
}
