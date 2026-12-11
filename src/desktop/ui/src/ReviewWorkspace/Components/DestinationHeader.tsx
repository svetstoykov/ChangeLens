import type { KeyboardEvent, RefObject } from "react";
import { Icon } from "../../Visuals/Components/Icon";
import { reviewDestinationHeadingId } from "../Constants/reviewNavigationConstants";
import type { SeverityCounts } from "../Models/SeverityCounts";
import type { WorkspaceTab } from "../Models/WorkspaceTab";
import { describeSeverityCount } from "../Services/describeSeveritySummary";

export interface DestinationTabItem {
  readonly id: WorkspaceTab;
  readonly label: string;
}

export interface DestinationHeaderProps {
  readonly context: string;
  readonly title: string;
  readonly tabs: readonly DestinationTabItem[];
  readonly activeTab: WorkspaceTab;
  readonly tabDomId: (id: WorkspaceTab) => string;
  readonly panelId: string;
  readonly drawerId: string;
  readonly tabRefs: RefObject<
    Partial<Record<WorkspaceTab, HTMLButtonElement | null>>
  >;
  readonly explanationOpen: boolean;
  readonly findingCounts: SeverityCounts | null;
  readonly onTab: (tab: WorkspaceTab) => void;
  readonly onTabKeyDown: (event: KeyboardEvent<HTMLDivElement>) => void;
  readonly onToggleExplanation: () => void;
  readonly onOpenMobileRail?: () => void;
}

function compactContextBadge(context: string): string {
  const areaMatch = /^Area\s+(\d+)\s+of\s+(\d+)$/i.exec(context.trim());
  if (areaMatch !== null) {
    return `Area ${areaMatch[1]}/${areaMatch[2]}`;
  }
  return context;
}

function hiddenFindingsBadge(counts: SeverityCounts | null): {
  readonly label: string;
  readonly severity: "critical" | "warning" | "info";
} | null {
  if (counts === null) return null;
  if (counts.critical > 0) {
    return {
      label: describeSeverityCount("critical", counts.critical),
      severity: "critical",
    };
  }
  if (counts.warning > 0) {
    return {
      label: describeSeverityCount("warning", counts.warning),
      severity: "warning",
    };
  }
  if (counts.info > 0) {
    return {
      label: describeSeverityCount("info", counts.info),
      severity: "info",
    };
  }
  return null;
}

export function DestinationHeader({
  context,
  title,
  tabs,
  activeTab,
  tabDomId,
  panelId,
  drawerId,
  tabRefs,
  explanationOpen,
  findingCounts,
  onTab,
  onTabKeyDown,
  onToggleExplanation,
  onOpenMobileRail,
}: DestinationHeaderProps) {
  const closedBadge = explanationOpen
    ? null
    : hiddenFindingsBadge(findingCounts);

  return (
    <header className="workspace-unified-bar">
      <div className="workspace-bar-left">
        {onOpenMobileRail !== undefined ? (
          <button
            type="button"
            className="ghost-button workspace-rail-toggle"
            aria-label="Open review sections"
            title="Review sections"
            onClick={onOpenMobileRail}
          >
            <Icon name="menu" />
          </button>
        ) : null}
        <span className="workspace-context-badge tabular-nums">
          {compactContextBadge(context)}
        </span>
        <h3
          id={reviewDestinationHeadingId}
          tabIndex={-1}
          className="workspace-bar-title"
          title={title}
        >
          {title}
        </h3>
      </div>

      <div
        className="workspace-tabs"
        role="tablist"
        aria-label="Destination content"
        onKeyDown={onTabKeyDown}
      >
        {tabs.map((item) => {
          const isSelected = activeTab === item.id;
          return (
            <button
              key={item.id}
              ref={(element) => {
                tabRefs.current[item.id] = element;
              }}
              type="button"
              role="tab"
              id={tabDomId(item.id)}
              className="workspace-tab"
              aria-selected={isSelected}
              aria-controls={panelId}
              tabIndex={isSelected ? 0 : -1}
              onClick={() => onTab(item.id)}
            >
              {item.label}
            </button>
          );
        })}
      </div>

      <div className="workspace-bar-right">
        <button
          type="button"
          className="explanation-toggle"
          aria-expanded={explanationOpen}
          aria-controls={explanationOpen ? drawerId : undefined}
          title={explanationOpen ? "Hide inspector" : "Show inspector"}
          onClick={onToggleExplanation}
        >
          <Icon name="panelRight" />
          <span>Inspector</span>
          {closedBadge === null ? null : (
            <span
              className="inspector-badge tabular-nums"
              data-severity={closedBadge.severity}
            >
              {closedBadge.label}
            </span>
          )}
        </button>
      </div>
    </header>
  );
}
