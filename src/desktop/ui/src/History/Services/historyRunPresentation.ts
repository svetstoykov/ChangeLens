import type { AnalysisRunFreshness } from "../../Analysis/Models/AnalysisRunFreshness";
import type { AnalysisTerminalRunState } from "../../Analysis/Models/AnalysisRunState";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { RepositoryHead } from "../../Repositories/Models/RepositoryHead";

export function describeRunOutcome(state: AnalysisTerminalRunState): string {
  switch (state) {
    case "completed":
      return "Completed";
    case "completedWithLimitations":
      return "Completed with limitations";
    case "failed":
      return "Failed";
    case "cancelled":
      return "Cancelled";
    case "interrupted":
      return "Interrupted";
  }
}

export function describeRunFreshness(freshness: AnalysisRunFreshness): string {
  switch (freshness) {
    case "current":
      return "Current";
    case "stale":
      return "Stale";
    case "unknown":
      return "Unknown";
  }
}

/** Names the analyzed source ref, falling back to the checked-out HEAD label Setup uses. */
export function describeRunSource(
  source: string | undefined,
  head: RepositoryHead,
): string {
  if (source !== undefined) return shortenTargetRef(source);
  return head.kind === "branch" ? head.name : "Detached HEAD";
}

export function formatRunRequestedAt(requestedAt: number): string {
  return new Date(requestedAt).toLocaleString(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  });
}
