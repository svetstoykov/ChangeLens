import { reviewFindingAnchorPrefix } from "../Constants/reviewNavigationConstants";

export function findingAnchorId(findingId: string): string {
  return `${reviewFindingAnchorPrefix}${findingId}`;
}
