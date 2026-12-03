import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisChangedFileStatus } from "../../Analysis/Models/AnalysisChangedFileStatus";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";

export interface ResolvedCanonicalFile {
  readonly path: string;
  readonly previousPath: string | null;
  readonly status: AnalysisChangedFileStatus;
  readonly withheld: boolean;
}

/**
 * Maps a cited `(path, side)` to the canonical changed file entry, so that
 * renamed files whose `before` quotes cite `previousPath` and `after` quotes
 * cite `path` both resolve to the same canonical record.
 */
export function resolveCanonicalFile(
  path: string,
  side: ReadingSide,
  changedFiles: readonly AnalysisChangedFile[] | null,
): ResolvedCanonicalFile | null {
  if (changedFiles === null) return null;

  if (side === "after") {
    const match = changedFiles.find((file) => file.path === path);
    if (match === undefined) return null;
    return {
      path: match.path,
      previousPath: match.previousPath,
      status: match.status,
      withheld: match.withheld,
    };
  }

  const primary = changedFiles.find(
    (file) => (file.previousPath ?? file.path) === path,
  );
  if (primary !== undefined) {
    return {
      path: primary.path,
      previousPath: primary.previousPath,
      status: primary.status,
      withheld: primary.withheld,
    };
  }

  const fallback = changedFiles.find((file) => file.path === path);
  if (fallback !== undefined) {
    return {
      path: fallback.path,
      previousPath: fallback.previousPath,
      status: fallback.status,
      withheld: fallback.withheld,
    };
  }

  return null;
}
