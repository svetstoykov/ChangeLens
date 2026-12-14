import type { ReactNode } from "react";
import type { ActionError } from "./Actions/Models/ActionError";
import { ActionAlert } from "./Actions/Components/ActionAlert";
import { Icon } from "./Visuals/Components/Icon";
import type { ColorTheme } from "./Visuals/Models/ColorTheme";

export interface TopbarRepository {
  readonly name: string;
  readonly canonicalPath: string;
  readonly headLabel: string;
  readonly isDetached: boolean;
}

export type TopbarFreshness = "current" | "stale" | "unknown" | "checking";

export interface TopbarComparison {
  readonly sourceLabel?: string;
  readonly targetLabel: string;
  readonly fullTargetRef: string;
  readonly freshness?: TopbarFreshness;
  readonly onRefresh?: () => void;
}

interface AppShellProps {
  readonly hasRepository?: boolean;
  readonly repository?: TopbarRepository | null;
  readonly comparison?: TopbarComparison | null;
  readonly topbarBack?: ReactNode;
  readonly topbarActions?: ReactNode;
  readonly onOpenAnotherRepository?: () => void;
  readonly onShowRepositories?: () => void;
  readonly onShowHistory?: () => void;
  readonly onShowCurrentChange?: () => void;
  readonly currentDestination?: "change" | "repositories" | "history";
  readonly showRepositoryNavigation?: boolean;
  readonly fullBleedMain?: boolean;
  readonly colorTheme: ColorTheme;
  readonly onToggleColorTheme: () => void;
  readonly themeError?: ActionError | null;
  readonly onDismissThemeError?: () => void;
  readonly children?: ReactNode;
}

const localFirstTooltip =
  "Local-first: only filtered evidence and optional context are sent to your configured AI provider";

function freshnessTooltip(freshness: TopbarFreshness): string {
  switch (freshness) {
    case "current":
      return "Comparison is up to date — click to refresh";
    case "stale":
      return "Repository changed since preparation — click to refresh";
    case "checking":
      return "Refreshing comparison…";
    case "unknown":
      return "Freshness not checked yet — click to refresh";
  }
}

export function AppShell({
  hasRepository = false,
  repository = null,
  comparison = null,
  topbarBack = null,
  topbarActions = null,
  onOpenAnotherRepository,
  onShowRepositories,
  onShowHistory,
  onShowCurrentChange,
  currentDestination = "change",
  showRepositoryNavigation = hasRepository,
  fullBleedMain = false,
  colorTheme,
  onToggleColorTheme,
  themeError = null,
  onDismissThemeError,
  children,
}: AppShellProps) {
  const nextTheme = colorTheme === "light" ? "dark" : "light";
  const themeLabel = `Switch to ${nextTheme} theme`;

  return (
    <div
      className="app-shell"
      data-has-repository={hasRepository}
      data-full-bleed={fullBleedMain ? "true" : undefined}
    >
      <aside className="app-rail" aria-label="Primary navigation">
        {showRepositoryNavigation ? (
          <nav className="rail-nav" aria-label="ChangeLens workspace">
            {hasRepository ? (
              <button
                className="rail-button"
                type="button"
                aria-label="Current change"
                title="Current change"
                aria-current={
                  currentDestination === "change" ? "page" : undefined
                }
                onClick={onShowCurrentChange}
              >
                <Icon name="currentChange" />
                <span className="rail-caption">Change</span>
              </button>
            ) : null}
            {hasRepository ? (
              <button
                className="rail-button"
                type="button"
                aria-label="History"
                title="History"
                aria-current={
                  currentDestination === "history" ? "page" : undefined
                }
                onClick={onShowHistory}
              >
                <Icon name="history" />
                <span className="rail-caption">History</span>
              </button>
            ) : null}
            <button
              className="rail-button"
              type="button"
              aria-label="Repositories"
              title="Repositories"
              aria-current={
                currentDestination === "repositories" ? "page" : undefined
              }
              onClick={onShowRepositories}
            >
              <Icon name="folder" />
              <span className="rail-caption">Repos</span>
            </button>
          </nav>
        ) : null}
        <div className="rail-footer">
          <button
            className="rail-button"
            type="button"
            aria-label={themeLabel}
            title={themeLabel}
            onClick={onToggleColorTheme}
          >
            <Icon name={colorTheme === "light" ? "moon" : "sun"} />
            <span className="rail-caption">Theme</span>
          </button>
          <span
            className="rail-privacy"
            role="img"
            aria-label={localFirstTooltip}
            title={localFirstTooltip}
          >
            <Icon name="shield" />
            <span className="rail-caption" aria-hidden="true">
              Local
            </span>
          </span>
        </div>
      </aside>

      <header className="command-topbar">
        <div className="topbar-left">
          {showRepositoryNavigation ? (
            <div className="topbar-compact-nav">
              <nav
                className="compact-nav-links"
                aria-label="Compact workspace navigation"
              >
                {hasRepository ? (
                  <button
                    className="topbar-icon-button"
                    type="button"
                    aria-label="Current change"
                    title="Current change"
                    aria-current={
                      currentDestination === "change" ? "page" : undefined
                    }
                    onClick={onShowCurrentChange}
                  >
                    <Icon name="currentChange" />
                  </button>
                ) : null}
                {hasRepository ? (
                  <button
                    className="topbar-icon-button"
                    type="button"
                    aria-label="History"
                    title="History"
                    aria-current={
                      currentDestination === "history" ? "page" : undefined
                    }
                    onClick={onShowHistory}
                  >
                    <Icon name="history" />
                  </button>
                ) : null}
                <button
                  className="topbar-icon-button"
                  type="button"
                  aria-label="Repositories"
                  title="Repositories"
                  aria-current={
                    currentDestination === "repositories" ? "page" : undefined
                  }
                  onClick={onShowRepositories}
                >
                  <Icon name="folder" />
                </button>
              </nav>
            </div>
          ) : null}

          {topbarBack}

          {repository !== null ? (
            <>
              <button
                className="topbar-repo-pill"
                type="button"
                title={`Switch repository (${repository.canonicalPath})`}
                aria-label={`Switch repository: ${repository.name}`}
                onClick={onOpenAnotherRepository}
                disabled={onOpenAnotherRepository === undefined}
              >
                <Icon name="folder" />
                <span className="topbar-repo-name">{repository.name}</span>
                <Icon name="chevronDown" className="topbar-pill-chevron" />
              </button>

              {currentDestination === "repositories" ? (
                <span className="topbar-breadcrumb">Repositories</span>
              ) : currentDestination === "history" ? (
                <span className="topbar-breadcrumb">History</span>
              ) : (
                <TopbarComparisonPill
                  repository={repository}
                  comparison={comparison}
                />
              )}
            </>
          ) : (
            <span className="topbar-app-title">
              {currentDestination === "repositories"
                ? "Repositories"
                : currentDestination === "history"
                  ? "History"
                  : "ChangeLens"}
            </span>
          )}
        </div>

        <div className="topbar-right">
          {topbarActions}
          <button
            className="topbar-icon-button topbar-compact-theme"
            type="button"
            aria-label={themeLabel}
            title={themeLabel}
            onClick={onToggleColorTheme}
          >
            <Icon name={colorTheme === "light" ? "moon" : "sun"} />
          </button>
        </div>
      </header>

      <main className="app-main">
        {themeError !== null ? (
          <ActionAlert error={themeError} className="action-alert theme-alert">
            {onDismissThemeError ? (
              <button type="button" onClick={onDismissThemeError}>
                Dismiss
              </button>
            ) : null}
          </ActionAlert>
        ) : null}
        {children}
      </main>
    </div>
  );
}

function TopbarComparisonPill({
  repository,
  comparison,
}: {
  readonly repository: TopbarRepository;
  readonly comparison: TopbarComparison | null;
}) {
  const headIcon = repository.isDetached ? "detached" : "branch";
  const sourceLabel = comparison?.sourceLabel ?? repository.headLabel;
  const comparisonSummary =
    comparison !== null
      ? `${sourceLabel} → ${comparison.targetLabel}`
      : repository.headLabel;
  const fullTitle =
    comparison !== null
      ? `${sourceLabel} → ${comparison.fullTargetRef}`
      : repository.headLabel;

  const freshness = comparison?.freshness;
  const canRefresh = comparison?.onRefresh !== undefined;

  return (
    <div className="topbar-branch-pill" title={fullTitle}>
      <Icon name={headIcon} className="topbar-branch-icon" />
      <code className="topbar-branch-ref">{comparisonSummary}</code>
      {freshness !== undefined ? (
        canRefresh ? (
          <button
            className="topbar-freshness-button"
            type="button"
            data-freshness={freshness}
            data-checking={freshness === "checking" ? "true" : undefined}
            aria-label={freshnessTooltip(freshness)}
            title={freshnessTooltip(freshness)}
            disabled={freshness === "checking"}
            onClick={comparison.onRefresh}
          >
            {freshness === "checking" ? (
              <Icon name="refresh" />
            ) : (
              <span className="topbar-freshness-dot" aria-hidden="true" />
            )}
          </button>
        ) : (
          <span
            className="topbar-freshness-indicator"
            data-freshness={freshness}
            title={freshnessTooltip(freshness)}
            aria-hidden="true"
          >
            <span className="topbar-freshness-dot" />
          </span>
        )
      ) : null}
    </div>
  );
}
