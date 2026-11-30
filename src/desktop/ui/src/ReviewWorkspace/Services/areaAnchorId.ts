import { reviewAreaAnchorPrefix } from "../Constants/reviewAnchors";

export function areaAnchorId(areaId: string): string {
  return `${reviewAreaAnchorPrefix}${areaId}`;
}
