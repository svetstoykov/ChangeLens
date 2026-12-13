import {
  useEffect,
  useId,
  useImperativeHandle,
  useRef,
  useState,
  type Ref,
} from "react";
import type { ComparisonTarget } from "../Models/ComparisonTarget";
import { Icon } from "../../Visuals/Components/Icon";

export interface TargetComboboxHandle {
  readonly focusInput: (options?: { readonly expand?: boolean }) => void;
}

interface TargetComboboxProps {
  readonly comboboxRef?: Ref<TargetComboboxHandle>;
  readonly label: string;
  readonly inputName?: string;
  readonly currentBranchName: string | null;
  readonly checkedOutFullNames?: readonly string[];
  readonly targets: readonly ComparisonTarget[];
  readonly selectedTarget: ComparisonTarget | null;
  readonly query: string;
  readonly nextCursor: string | null;
  readonly unsupportedTargetCount: number;
  readonly isDiscovering: boolean;
  readonly discoveryFailed: boolean;
  readonly onQueryChange: (query: string) => void;
  readonly onSelect: (target: ComparisonTarget) => void;
  readonly onLoadMore: () => void;
  readonly onRetryDiscovery?: () => void;
}

function isCurrentBranchTarget(
  target: ComparisonTarget,
  currentBranchName: string | null,
): boolean {
  if (currentBranchName === null || target.kind !== "local") {
    return false;
  }
  return (
    target.name === currentBranchName ||
    target.fullName === `refs/heads/${currentBranchName}`
  );
}

export function TargetCombobox({
  comboboxRef,
  label,
  inputName = "comparisonTarget",
  currentBranchName,
  checkedOutFullNames = [],
  targets,
  selectedTarget,
  query,
  nextCursor,
  unsupportedTargetCount,
  isDiscovering,
  discoveryFailed,
  onQueryChange,
  onSelect,
  onLoadMore,
  onRetryDiscovery,
}: TargetComboboxProps) {
  const listId = useId();
  const inputRef = useRef<HTMLInputElement>(null);
  const suppressFocusExpandRef = useRef(false);
  const listboxRef = useRef<HTMLDivElement>(null);
  const [expanded, setExpanded] = useState(false);
  const [activeIndex, setActiveIndex] = useState(-1);

  useImperativeHandle(
    comboboxRef,
    () => ({
      focusInput({ expand = false } = {}) {
        suppressFocusExpandRef.current = !expand;
        if (!expand) setExpanded(false);
        inputRef.current?.focus();
      },
    }),
    [],
  );

  const localTargets = targets.filter((target) => target.kind === "local");
  const remoteTargets = targets.filter(
    (target) => target.kind === "remoteTracking",
  );
  const groupedTargets = [...localTargets, ...remoteTargets];
  const selectedCheckedOut =
    selectedTarget !== null &&
    checkedOutFullNames.includes(selectedTarget.fullName);
  const isDisabledAt = (index: number): boolean => {
    const target = groupedTargets[index];
    return (
      target === undefined || isCurrentBranchTarget(target, currentBranchName)
    );
  };

  const clampedActiveIndex =
    groupedTargets.length === 0 ||
    activeIndex < 0 ||
    isDisabledAt(Math.min(activeIndex, groupedTargets.length - 1))
      ? -1
      : Math.min(activeIndex, groupedTargets.length - 1);

  useEffect(() => {
    if (!expanded || clampedActiveIndex < 0) return;
    listboxRef.current
      ?.querySelector<HTMLElement>('[data-active="true"]')
      ?.scrollIntoView?.({ block: "nearest" });
  }, [expanded, clampedActiveIndex]);

  function findNextEnabled(start: number, step: 1 | -1): number {
    for (
      let index = start;
      index >= 0 && index < groupedTargets.length;
      index += step
    ) {
      if (!isDisabledAt(index)) {
        return index;
      }
    }
    return clampedActiveIndex;
  }

  function moveActive(direction: "next" | "prev" | "first" | "last") {
    if (groupedTargets.length === 0) return;
    setExpanded(true);
    let nextIndex: number;
    if (direction === "first") {
      nextIndex = findNextEnabled(0, 1);
    } else if (direction === "last") {
      nextIndex = findNextEnabled(groupedTargets.length - 1, -1);
    } else if (direction === "next") {
      nextIndex = findNextEnabled(
        clampedActiveIndex < 0 ? 0 : clampedActiveIndex + 1,
        1,
      );
    } else {
      nextIndex = findNextEnabled(
        clampedActiveIndex < 0
          ? groupedTargets.length - 1
          : clampedActiveIndex - 1,
        -1,
      );
    }
    setActiveIndex(nextIndex);
  }

  function choose(target: ComparisonTarget) {
    if (isCurrentBranchTarget(target, currentBranchName)) return;
    onSelect(target);
    if (query !== "") onQueryChange("");
    setActiveIndex(-1);
    setExpanded(false);
  }

  function chooseActive() {
    const target = groupedTargets[clampedActiveIndex];
    if (
      target === undefined ||
      isCurrentBranchTarget(target, currentBranchName)
    )
      return;
    choose(target);
  }

  const inputPlaceholder = expanded
    ? selectedTarget
      ? `Search branches (selected: ${selectedTarget.name})`
      : "Search local and cached remote branches"
    : selectedTarget === null
      ? `Choose ${label.toLowerCase()}…`
      : "";
  const collapsedLabel =
    !expanded && query === "" ? (selectedTarget?.name ?? null) : null;

  return (
    <div
      className="target-combobox-inline"
      onBlur={(event) => {
        if (
          !(event.relatedTarget instanceof Node) ||
          !event.currentTarget.contains(event.relatedTarget)
        ) {
          setExpanded(false);
          setActiveIndex(-1);
          if (query !== "") onQueryChange("");
        }
      }}
    >
      <label className="sr-only" htmlFor={`${listId}-input`}>
        {label}
      </label>
      <div className="combobox">
        <div
          className="combobox-field"
          data-expanded={expanded}
          data-selected-badge={
            !expanded && selectedCheckedOut ? "true" : undefined
          }
        >
          <Icon name={expanded ? "search" : "branch"} />
          <input
            ref={inputRef}
            id={`${listId}-input`}
            name={inputName}
            role="combobox"
            aria-label={
              selectedTarget === null
                ? label
                : `${label}: ${selectedTarget.name}`
            }
            aria-autocomplete="list"
            aria-controls={listId}
            aria-expanded={expanded}
            aria-activedescendant={
              expanded && clampedActiveIndex >= 0
                ? `${listId}-option-${clampedActiveIndex}`
                : undefined
            }
            autoComplete="off"
            placeholder={inputPlaceholder}
            title={collapsedLabel ?? undefined}
            value={query}
            onChange={(event) => {
              onQueryChange(event.target.value);
              setExpanded(true);
              setActiveIndex(-1);
            }}
            onClick={() => {
              suppressFocusExpandRef.current = false;
              setExpanded(true);
            }}
            onFocus={() => {
              if (suppressFocusExpandRef.current) {
                suppressFocusExpandRef.current = false;
                return;
              }
              setExpanded(true);
            }}
            onKeyDown={(event) => {
              switch (event.key) {
                case "ArrowDown":
                  event.preventDefault();
                  moveActive("next");
                  break;
                case "ArrowUp":
                  event.preventDefault();
                  moveActive("prev");
                  break;
                case "Home":
                  event.preventDefault();
                  moveActive("first");
                  break;
                case "End":
                  event.preventDefault();
                  moveActive("last");
                  break;
                case "Enter":
                  event.preventDefault();
                  chooseActive();
                  break;
                case "Escape":
                  if (query !== "") onQueryChange("");
                  setExpanded(false);
                  setActiveIndex(-1);
                  break;
              }
            }}
          />
          {collapsedLabel !== null ? (
            <span className="combobox-collapsed-label" aria-hidden="true">
              {collapsedLabel}
            </span>
          ) : null}
          {!expanded && selectedCheckedOut ? (
            <span className="option-checked-out-badge combobox-selected-badge">
              checked out
            </span>
          ) : null}
          <Icon name="chevronDown" className="combobox-chevron" />
        </div>
        {expanded ? (
          <div className="target-listbox" ref={listboxRef}>
            <div
              className="target-listbox-options"
              id={listId}
              role="listbox"
              aria-label="Comparison targets"
            >
              <TargetGroup
                id={listId}
                label="Local branches"
                targets={localTargets}
                currentBranchName={currentBranchName}
                checkedOutFullNames={checkedOutFullNames}
                startIndex={0}
                activeIndex={clampedActiveIndex}
                selectedTarget={selectedTarget}
                onSelect={choose}
              />
              <TargetGroup
                id={listId}
                label="Cached remote branches"
                targets={remoteTargets}
                currentBranchName={currentBranchName}
                checkedOutFullNames={checkedOutFullNames}
                startIndex={localTargets.length}
                activeIndex={clampedActiveIndex}
                selectedTarget={selectedTarget}
                onSelect={choose}
              />
            </div>
            {discoveryFailed ? (
              <div className="target-empty" role="alert">
                <Icon name="info" />
                <p>The branch list could not be loaded.</p>
                {onRetryDiscovery !== undefined ? (
                  <button
                    className="load-more-button"
                    type="button"
                    onMouseDown={(event) => event.preventDefault()}
                    onClick={onRetryDiscovery}
                  >
                    Retry
                  </button>
                ) : null}
              </div>
            ) : targets.length === 0 && !isDiscovering ? (
              <div className="target-empty">
                <Icon name="info" />
                <p>No supported targets match this search.</p>
              </div>
            ) : null}
            {isDiscovering ? (
              <p className="target-loading inline-progress" role="status">
                <Icon name="refresh" />
                Loading branches…
              </p>
            ) : null}
            {unsupportedTargetCount > 0 ? (
              <p className="target-unsupported-note">
                <Icon name="info" />
                {unsupportedTargetCount} unsupported{" "}
                {unsupportedTargetCount === 1 ? "target" : "targets"} hidden.
              </p>
            ) : null}
            {nextCursor !== null ? (
              <button
                className="load-more-button"
                type="button"
                onMouseDown={(event) => event.preventDefault()}
                onClick={onLoadMore}
                disabled={isDiscovering}
              >
                Load more branches
              </button>
            ) : null}
          </div>
        ) : null}
      </div>
    </div>
  );
}

interface TargetGroupProps {
  readonly id: string;
  readonly label: string;
  readonly targets: readonly ComparisonTarget[];
  readonly currentBranchName: string | null;
  readonly checkedOutFullNames: readonly string[];
  readonly startIndex: number;
  readonly activeIndex: number;
  readonly selectedTarget: ComparisonTarget | null;
  readonly onSelect: (target: ComparisonTarget) => void;
}

function TargetGroup({
  id,
  label,
  targets,
  currentBranchName,
  checkedOutFullNames,
  startIndex,
  activeIndex,
  selectedTarget,
  onSelect,
}: TargetGroupProps) {
  if (targets.length === 0) return null;
  return (
    <div className="target-group" role="group" aria-label={label}>
      <strong>{label}</strong>
      {targets.map((target, index) => {
        const targetIndex = startIndex + index;
        const isCurrent = isCurrentBranchTarget(target, currentBranchName);
        const isCheckedOut = checkedOutFullNames.includes(target.fullName);
        const isSelected = target.fullName === selectedTarget?.fullName;
        return (
          <button
            id={`${id}-option-${targetIndex}`}
            key={target.fullName}
            role="option"
            type="button"
            tabIndex={-1}
            disabled={isCurrent}
            aria-disabled={isCurrent ? "true" : undefined}
            aria-selected={isSelected}
            data-active={targetIndex === activeIndex ? "true" : undefined}
            data-current-branch={isCurrent ? "true" : undefined}
            onMouseDown={(event) => event.preventDefault()}
            onClick={() => onSelect(target)}
          >
            <Icon name="branch" />
            <code>{target.name}</code>
            {isCurrent ? (
              <span className="option-current-badge">Current branch</span>
            ) : null}
            {isCheckedOut ? (
              <span className="option-checked-out-badge">checked out</span>
            ) : null}
            {isSelected && !isCurrent ? (
              <Icon name="check" className="option-check" />
            ) : null}
          </button>
        );
      })}
    </div>
  );
}
