import { useCallback, useEffect, useState } from "react";
import type { ActionError } from "../../Actions/Models/ActionError";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { AnalysisClient } from "../../Analysis/Interfaces/AnalysisClient";
import type { AnalysisFileContent } from "../../Analysis/Models/AnalysisFileContent";
import type { ReadingCitation } from "../../Analysis/Models/ReadingCitation";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";
import type { FilePairContent } from "../Models/FilePairContent";
import type { RailFile } from "../Models/RailFile";

type LoadedFilePairContent = Extract<
  FilePairContent,
  { readonly kind: "loaded" }
>;

interface FailedFileEntry {
  readonly path: string;
  readonly retryToken: number;
  readonly error: ActionError;
}

interface RunFileContentCache {
  readonly runId: string;
  readonly loaded: ReadonlyMap<string, LoadedFilePairContent>;
  readonly failed: FailedFileEntry | null;
}

export interface UseRunFileContentResult {
  readonly content: FilePairContent;
  readonly retry: () => void;
}

/**
 * Loads and caches frozen before/after file content for the active run.
 * Changed files fetch `previousPath ?? path` on `before` and `path` on `after`;
 * unchanged context files request only the side(s) cited in the reading model.
 */
export function useRunFileContent(
  analysisClient: AnalysisClient,
  runId: string,
  file: RailFile | null,
  citations: readonly ReadingCitation[],
  relatedTestPaths: ReadonlySet<string>,
): UseRunFileContentResult {
  const [cache, setCache] = useState<RunFileContentCache>(() => ({
    runId,
    loaded: new Map(),
    failed: null,
  }));
  const [retryToken, setRetryToken] = useState(0);

  const currentPath = file?.path ?? null;
  const currentRunCache = cache.runId === runId ? cache : null;
  const cachedLoaded =
    currentPath !== null ? currentRunCache?.loaded.get(currentPath) : undefined;
  const cachedFailed =
    currentPath !== null &&
    currentRunCache?.failed !== null &&
    currentRunCache?.failed !== undefined &&
    currentRunCache.failed.path === currentPath &&
    currentRunCache.failed.retryToken === retryToken
      ? currentRunCache.failed.error
      : null;

  useEffect(() => {
    if (file === null || cachedLoaded !== undefined) {
      return undefined;
    }

    let isActive = true;
    const targetPath = file.path;

    async function fetchContent(): Promise<void> {
      try {
        let before: AnalysisFileContent | null = null;
        let after: AnalysisFileContent | null = null;

        if (file!.changed || file!.status !== "unchanged") {
          [before, after] = await Promise.all([
            analysisClient.getFileContent(
              runId,
              file!.previousPath ?? file!.path,
              "before",
            ),
            analysisClient.getFileContent(runId, file!.path, "after"),
          ]);
        } else {
          const sides = new Set(resolveUnchangedSides(file!.path, citations));
          if (relatedTestPaths.has(file!.path)) {
            sides.add("after");
          }
          if (sides.has("before") && sides.has("after")) {
            [before, after] = await Promise.all([
              analysisClient.getFileContent(runId, file!.path, "before"),
              analysisClient.getFileContent(runId, file!.path, "after"),
            ]);
          } else if (sides.has("before")) {
            before = await analysisClient.getFileContent(
              runId,
              file!.path,
              "before",
            );
          } else {
            after = await analysisClient.getFileContent(
              runId,
              file!.path,
              "after",
            );
          }
        }

        if (!isActive) return;

        const loadedPair: LoadedFilePairContent = {
          kind: "loaded",
          before,
          after,
        };
        setCache((previous) => {
          const nextLoaded =
            previous.runId === runId
              ? new Map(previous.loaded)
              : new Map<string, LoadedFilePairContent>();
          nextLoaded.set(targetPath, loadedPair);
          return {
            runId,
            loaded: nextLoaded,
            failed:
              previous.runId === runId && previous.failed?.path !== targetPath
                ? previous.failed
                : null,
          };
        });
      } catch (err: unknown) {
        if (!isActive) return;
        const error = normalizeActionError(err);
        setCache((previous) => ({
          runId,
          loaded:
            previous.runId === runId
              ? previous.loaded
              : new Map<string, LoadedFilePairContent>(),
          failed: { path: targetPath, retryToken, error },
        }));
      }
    }

    void fetchContent();

    return () => {
      isActive = false;
    };
  }, [
    analysisClient,
    runId,
    file,
    citations,
    relatedTestPaths,
    retryToken,
    cachedLoaded,
  ]);

  const content: FilePairContent =
    cachedLoaded !== undefined
      ? cachedLoaded
      : cachedFailed !== null
        ? { kind: "failed", error: cachedFailed }
        : { kind: "loading" };

  const retry = useCallback(() => {
    setCache((previous) => {
      if (previous.runId !== runId || currentPath === null) {
        return { runId, loaded: new Map(), failed: null };
      }
      const nextLoaded = new Map(previous.loaded);
      nextLoaded.delete(currentPath);
      return { runId, loaded: nextLoaded, failed: null };
    });
    setRetryToken((token) => token + 1);
  }, [runId, currentPath]);

  return { content, retry };
}

function resolveUnchangedSides(
  path: string,
  citations: readonly ReadingCitation[],
): ReadonlySet<ReadingSide> {
  let hasBefore = false;
  let hasAfter = false;
  for (const citation of citations) {
    if (citation.path !== path) continue;
    if (citation.side === "before") hasBefore = true;
    if (citation.side === "after") hasAfter = true;
    if (hasBefore && hasAfter) break;
  }
  if (!hasBefore && !hasAfter) return new Set(["after"]);
  const sides = new Set<ReadingSide>();
  if (hasBefore) sides.add("before");
  if (hasAfter) sides.add("after");
  return sides;
}
