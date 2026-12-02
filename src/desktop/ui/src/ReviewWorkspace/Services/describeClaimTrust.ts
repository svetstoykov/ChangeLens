import type { ReadingTrust } from "../../Analysis/Models/ReadingTrust";
import type { ClaimTrustLabel } from "../Models/ClaimTrustLabel";

/** Maps a claim's trust to its label: none while the checker did not run, `verified` when checked or derived, `notVerified` otherwise. */
export function describeClaimTrust(
  trust: ReadingTrust,
  checkerRan: boolean,
): ClaimTrustLabel {
  if (!checkerRan) return null;
  return trust === "unchecked" ? "notVerified" : "verified";
}
