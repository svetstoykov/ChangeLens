/** The per-claim trust label: `notVerified` when the checker ran without confirming the claim, `verified` when it is checked or derived, `null` when the checker did not run. */
export type ClaimTrustLabel = "notVerified" | "verified" | null;
