import type { CodeMarker } from "../Models/CodeMarker";
import type { CodeViewMode } from "../Models/CodeViewMode";
import type { RailFile } from "../Models/RailFile";
import type { WorkspaceTab } from "../Models/WorkspaceTab";

export function isCodeViewTab(tab: WorkspaceTab): tab is CodeViewMode {
  return tab === "keyChanges" || tab === "fullDiff" || tab === "fullFile";
}

export function defaultCodeModeForFile(file: RailFile): CodeViewMode {
  return !file.changed || file.status === "unchanged"
    ? "fullFile"
    : "keyChanges";
}

export function resolveCodeModeForFile(
  file: RailFile,
  savedByFile: ReadonlyMap<string, CodeViewMode>,
  fallbackCodeMode: CodeViewMode | null = null,
): CodeViewMode {
  const saved = savedByFile.get(file.path);
  if (saved !== undefined) return saved;
  if (!file.changed || file.status === "unchanged") return "fullFile";
  return fallbackCodeMode ?? "keyChanges";
}

/**
 * Picks the code view mode for a marker jump (Phase 4 decision D4):
 * - Unchanged context files open in Full file.
 * - Modified/renamed files in Full file switch to Key changes when jumping to
 *   a `before`-side citation (deleted files already show `before` in Full file).
 * - Otherwise keeps the current code mode (or defaults to Key changes).
 */
export function resolveCodeModeForJump(
  file: RailFile | null,
  marker: CodeMarker,
  currentMode: CodeViewMode | null,
): CodeViewMode {
  if (file !== null && (!file.changed || file.status === "unchanged")) {
    return "fullFile";
  }
  const baseMode =
    currentMode ??
    (file !== null ? defaultCodeModeForFile(file) : "keyChanges");
  if (
    baseMode === "fullFile" &&
    marker.side === "before" &&
    file?.status !== "deleted"
  ) {
    return "keyChanges";
  }
  return baseMode;
}
