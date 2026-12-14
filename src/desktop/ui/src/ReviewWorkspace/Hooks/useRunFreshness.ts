import { useCallback, useEffect, useRef, useState } from "react";
import type { AnalysisRunSummary } from "../../Analysis/Models/AnalysisRunSummary";
import type { ComparisonClient } from "../../Comparisons/Interfaces/ComparisonClient";

export type RunFreshness = "checking" | "current" | "stale" | "unknown";

/**
 * Rechecks an opened run's stored comparison token against the repository,
 * initially and whenever the window regains focus. Failures leave the run's
 * freshness unknown rather than claiming it changed.
 */
export function useRunFreshness(
  comparisonClient: ComparisonClient,
  summary: AnalysisRunSummary,
): RunFreshness {
  const { target, source, freshnessToken } = summary.comparison;
  const path = summary.repository.canonicalPath;
  const [freshness, setFreshness] = useState<RunFreshness>("checking");
  const epochRef = useRef(0);
  const activeRef = useRef(true);

  const check = useCallback(async () => {
    const epoch = ++epochRef.current;
    try {
      const result = await comparisonClient.checkFreshness({
        path,
        target,
        ...(source === undefined ? {} : { source }),
        freshnessToken,
      });
      if (epoch !== epochRef.current || !activeRef.current) return;
      setFreshness(result.state);
    } catch {
      if (epoch !== epochRef.current || !activeRef.current) return;
      setFreshness("unknown");
    }
  }, [comparisonClient, path, target, source, freshnessToken]);

  useEffect(() => {
    activeRef.current = true;
    queueMicrotask(() => void check());
    const onFocus = () => void check();
    window.addEventListener("focus", onFocus);
    return () => {
      activeRef.current = false;
      epochRef.current += 1;
      window.removeEventListener("focus", onFocus);
    };
  }, [check]);

  return freshness;
}
