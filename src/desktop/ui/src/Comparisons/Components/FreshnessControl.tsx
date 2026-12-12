import type { ComparisonFreshnessState } from "../Models/ComparisonWorkspaceState";
import { Icon } from "../../Visuals/Components/Icon";

interface FreshnessControlProps {
  readonly freshness: ComparisonFreshnessState;
  readonly hasTarget: boolean;
  readonly isBusy: boolean;
  readonly onRefresh: () => void;
}

export function FreshnessControl({
  freshness,
  hasTarget,
  isBusy,
  onRefresh,
}: FreshnessControlProps) {
  if (!hasTarget) return null;
  const label =
    freshness === "current"
      ? "Current"
      : freshness === "checking" || isBusy
        ? "Checking"
        : freshness === "stale"
          ? "Stale"
          : "Unknown";
  const isUnavailable = freshness === "checking" || isBusy;

  return (
    <div
      className="freshness-inline"
      aria-label="Comparison freshness"
      data-freshness={isBusy ? "checking" : freshness}
    >
      <span className="freshness-dot" aria-hidden="true" />
      <span className="freshness-label">{label}</span>
      <button
        className="ghost-button freshness-refresh-button"
        type="button"
        aria-label="Refresh comparison"
        title="Refresh comparison"
        data-checking={isUnavailable ? "true" : undefined}
        onClick={() => {
          if (!isUnavailable) onRefresh();
        }}
        aria-disabled={isUnavailable}
      >
        <Icon name="refresh" />
      </button>
    </div>
  );
}
