import type { EvidenceFocus } from "../Models/EvidenceFocus";

/** Whether two evidence focuses select the same evidence: the same file, claim, or named node set. */
export function isSameEvidenceFocus(
  current: EvidenceFocus,
  target: EvidenceFocus,
): boolean {
  switch (current.kind) {
    case "all":
      return target.kind === "all";
    case "file":
      return target.kind === "file" && target.path === current.path;
    case "claim":
      return target.kind === "claim" && target.claimId === current.claimId;
    case "nodes":
      return target.kind === "nodes" && target.label === current.label;
  }
}
