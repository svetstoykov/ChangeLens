import { useEffect, useState } from "react";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { LastAnalysisResult } from "../Models/LastAnalysisResult";

interface LastAnalysisLinkProps {
  readonly result: LastAnalysisResult;
  readonly disabled: boolean;
  readonly onOpen: (runId: string) => void;
}

const tickIntervalMilliseconds = 60_000;
const relativeTimeFormat = new Intl.RelativeTimeFormat("en", {
  numeric: "auto",
});

function formatTimeSince(completedAt: number, now: number): string {
  const minutes = Math.floor((now - completedAt) / 60_000);
  if (minutes < 1) return "just now";
  if (minutes < 60) return relativeTimeFormat.format(-minutes, "minute");
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return relativeTimeFormat.format(-hours, "hour");
  return relativeTimeFormat.format(-Math.floor(hours / 24), "day");
}

export function LastAnalysisLink({
  result,
  disabled,
  onOpen,
}: LastAnalysisLinkProps) {
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    const interval = window.setInterval(
      () => setNow(Date.now()),
      tickIntervalMilliseconds,
    );
    return () => window.clearInterval(interval);
  }, []);

  return (
    <p className="last-analysis-link">
      <span>Last analysis</span>
      <code title={result.target}>{shortenTargetRef(result.target)}</code>
      <span>{formatTimeSince(result.completedAt, now)}</span>
      <button
        type="button"
        disabled={disabled}
        onClick={() => onOpen(result.runId)}
      >
        Open results
      </button>
    </p>
  );
}
