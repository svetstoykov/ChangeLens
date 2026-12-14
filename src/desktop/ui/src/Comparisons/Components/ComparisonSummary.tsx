import type { IconName } from "../../Visuals/Components/Icon";
import { Icon } from "../../Visuals/Components/Icon";
import type { ComparisonReadiness } from "../Models/ComparisonReadiness";
import type {
  ComparisonFreshnessState,
  RemoteBaselineStatus,
} from "../Models/ComparisonWorkspaceState";
import type { PreparedComparison } from "../Models/PreparedComparison";
import type { AnalysisStartBlockedReason } from "../../Analysis/Models/AnalysisStartBlockedReason";

interface ComparisonSummaryProps {
  readonly preparedComparison: PreparedComparison | null;
  readonly freshness: ComparisonFreshnessState;
  readonly preparationFailedTarget: string | null;
  readonly blockedReason: AnalysisStartBlockedReason | null;
  readonly isPreparing: boolean;
  readonly isRefreshing: boolean;
}

export function ComparisonSummary({
  preparedComparison,
  freshness,
  preparationFailedTarget,
  blockedReason,
  isPreparing,
  isRefreshing,
}: ComparisonSummaryProps) {
  const hint = describeBlockedHint(blockedReason);

  if (isPreparing) {
    return (
      <div className="setup-stats-inline" role="status">
        <span className="setup-readiness-pill" data-readiness="checking">
          <Icon name="refresh" className="spin-icon" />
          Preparing comparison…
        </span>
      </div>
    );
  }

  if (preparedComparison === null) {
    return (
      <div className="setup-stats-inline" role="status">
        {preparationFailedTarget === null ? (
          <span className="setup-stats-empty">
            Select a baseline branch to see change counts and readiness.
          </span>
        ) : (
          <span className="setup-readiness-pill" data-readiness="conflicts">
            <Icon name="alertOctagon" />
            Could not prepare comparison with{" "}
            <code>{preparationFailedTarget}</code>
          </span>
        )}
        {blockedReason === "providerNotConfigured" && hint !== null ? (
          <span className="setup-blocked-hint">{hint}</span>
        ) : null}
      </div>
    );
  }

  const readinessPill = describeReadinessPill(
    preparedComparison.readiness,
    isRefreshing ? "checking" : freshness,
  );

  return (
    <div className="setup-stats-inline">
      <span
        className="setup-readiness-pill"
        data-readiness={readinessPill.state}
        role="status"
      >
        <Icon
          name={readinessPill.icon}
          className={readinessPill.spinning ? "spin-icon" : undefined}
        />
        {readinessPill.label}
      </span>

      <span className="setup-stat-divider" aria-hidden="true" />

      <dl className="setup-stat-pills" aria-label="Comparison counts">
        <div className="setup-stat-pill">
          <dt className="sr-only">Changed files</dt>
          <dd className="tabular-nums">
            <strong>{preparedComparison.changedFileTotal}</strong>{" "}
            {preparedComparison.changedFileTotal === 1 ? "file" : "files"}
          </dd>
        </div>
        <div className="setup-stat-pill">
          <dt className="sr-only">Current commits</dt>
          <dd className="tabular-nums">
            <strong>{preparedComparison.currentWorkCommitCount}</strong>{" "}
            {preparedComparison.currentWorkCommitCount === 1
              ? "commit"
              : "commits"}
          </dd>
        </div>
        {preparedComparison.targetOnlyCommitCount > 0 ? (
          <div className="setup-stat-pill">
            <dt className="sr-only">Target-only commits</dt>
            <dd className="tabular-nums">
              <strong>{preparedComparison.targetOnlyCommitCount}</strong>{" "}
              target-only
            </dd>
          </div>
        ) : null}
        {preparedComparison.readiness.state === "conflicts" ? (
          <div className="setup-stat-pill" data-tone="danger">
            <dt className="sr-only">Conflicted files</dt>
            <dd className="tabular-nums">
              <strong>
                {preparedComparison.readiness.conflictedFileCount}
              </strong>{" "}
              conflicted
            </dd>
          </div>
        ) : null}
      </dl>

      {hint !== null ? (
        <span className="setup-blocked-hint">{hint}</span>
      ) : null}
    </div>
  );
}

export function UncommittedExclusionStrip({
  comparison,
}: {
  readonly comparison: PreparedComparison;
}) {
  if (comparison.uncommittedFileTotal <= 0) return null;

  const breakdown: string[] = [];
  if (comparison.stagedFileCount > 0) {
    breakdown.push(`${comparison.stagedFileCount} staged`);
  }
  if (comparison.unstagedFileCount > 0) {
    breakdown.push(`${comparison.unstagedFileCount} unstaged`);
  }
  if (comparison.untrackedFileCount > 0) {
    breakdown.push(`${comparison.untrackedFileCount} untracked`);
  }

  return (
    <div className="uncommitted-strip" role="status">
      <Icon name="warning" />
      <p>
        <strong className="tabular-nums">
          {comparison.uncommittedFileTotal} uncommitted{" "}
          {comparison.uncommittedFileTotal === 1 ? "file" : "files"} excluded
        </strong>
        {breakdown.length > 0 ? (
          <span className="uncommitted-breakdown tabular-nums">
            {" "}
            — {breakdown.join(" · ")}.
          </span>
        ) : (
          "."
        )}{" "}
        ChangeLens analyzes committed branch changes only.
      </p>
    </div>
  );
}

export function RemoteBaselineBanner({
  name,
  status,
  onRefresh,
  onCancel,
}: {
  readonly name: string;
  readonly status: RemoteBaselineStatus;
  readonly onRefresh: () => void;
  readonly onCancel: () => void;
}) {
  if (status === "idle" || status === "current") return null;

  const presentation = describeRemoteBaselineStatus(status);

  return (
    <div className="remote-baseline-notice" data-status={status} role="status">
      <Icon
        name={presentation.icon}
        className={
          status === "checking" || status === "refreshing"
            ? "spin-icon"
            : undefined
        }
      />
      <p className="remote-baseline-notice-body">
        <strong>{presentation.title}:</strong> <code>{name}</code>{" "}
        {presentation.detail}
      </p>
      {status === "moved" ? (
        <button
          type="button"
          className="secondary-button remote-baseline-notice-action"
          onClick={onRefresh}
        >
          <Icon name="refresh" />
          Fetch
        </button>
      ) : null}
      {status === "refreshing" ? (
        <button
          type="button"
          className="secondary-button remote-baseline-notice-action"
          onClick={onCancel}
        >
          Cancel
        </button>
      ) : null}
    </div>
  );
}

export function SetupTechnicalDetails({
  comparison,
}: {
  readonly comparison: PreparedComparison;
}) {
  return (
    <details className="setup-technical-details">
      <summary>
        <span>Technical details</span>
        <Icon name="chevronDown" />
      </summary>
      <div className="setup-technical-body">
        <dl className="setup-technical-grid">
          <div>
            <dt>Target ref</dt>
            <dd>
              <code>{comparison.target.fullName}</code>
            </dd>
          </div>
          <div>
            <dt>Target revision</dt>
            <dd>
              <code>{comparison.target.revision}</code>
            </dd>
          </div>
          <div>
            <dt>Merge base</dt>
            <dd>
              <code>{comparison.mergeBaseRevision}</code>
            </dd>
          </div>
          {comparison.source === undefined ? (
            <div>
              <dt>Working copy</dt>
              <dd className="tabular-nums">
                <code>
                  {comparison.stagedFileCount} staged ·{" "}
                  {comparison.unstagedFileCount} unstaged ·{" "}
                  {comparison.untrackedFileCount} untracked
                </code>
              </dd>
            </div>
          ) : null}
        </dl>
        {comparison.source === undefined ? (
          <p className="fact-note">
            File categories can overlap when the same file has both staged and
            unstaged changes.
          </p>
        ) : null}
      </div>
    </details>
  );
}

function describeBlockedHint(
  blockedReason: AnalysisStartBlockedReason | null,
): string | null {
  switch (blockedReason) {
    case "conflicts":
      return "Resolve conflicts outside ChangeLens, then refresh.";
    case "noCommittedChanges":
      return "No committed branch changes to analyze.";
    case "providerNotConfigured":
      return "Set up an AI provider before starting.";
    case "comparisonNotReady":
      return "Refresh to verify the comparison before starting.";
    default:
      return null;
  }
}

function describeReadinessPill(
  readiness: ComparisonReadiness,
  freshness: ComparisonFreshnessState,
): {
  readonly state: ComparisonFreshnessState | ComparisonReadiness["state"];
  readonly icon: IconName;
  readonly label: string;
  readonly spinning?: boolean;
} {
  if (freshness === "checking") {
    return {
      state: "checking",
      icon: "refresh",
      label: "Checking freshness…",
      spinning: true,
    };
  }
  if (freshness === "stale") {
    return { state: "stale", icon: "warning", label: "Stale" };
  }
  if (freshness === "unknown") {
    return { state: "unknown", icon: "warning", label: "Freshness unknown" };
  }
  switch (readiness.state) {
    case "empty":
      return { state: "empty", icon: "info", label: "No committed changes" };
    case "conflicts":
      return { state: "conflicts", icon: "conflict", label: "Conflicts" };
    case "ready":
      return { state: "ready", icon: "check", label: "Ready" };
  }
}

function describeRemoteBaselineStatus(
  status: Exclude<RemoteBaselineStatus, "idle" | "current">,
): {
  readonly icon: IconName;
  readonly title: string;
  readonly detail: string;
} {
  switch (status) {
    case "checking":
      return {
        icon: "refresh",
        title: "Checking remote baseline",
        detail: "is being compared with its remote.",
      };
    case "moved":
      return {
        icon: "warning",
        title: "Remote baseline moved",
        detail: "has new commits that are not fetched yet.",
      };
    case "refreshing":
      return {
        icon: "refresh",
        title: "Fetching remote baseline",
        detail: "is being updated from its remote.",
      };
    case "unreachable":
      return {
        icon: "warning",
        title: "Remote check unavailable",
        detail: "could not be checked and may be out of date.",
      };
  }
}
