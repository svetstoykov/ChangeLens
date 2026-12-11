import { useEffect, useState } from "react";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import { Icon } from "../../Visuals/Components/Icon";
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
    <section
      className="last-analysis-card"
      aria-label="Last analysis in this session"
    >
      <div className="last-analysis-meta">
        <span className="eyebrow">Last analysis in this session</span>
        <div className="last-analysis-summary">
          <Icon name="branch" />
          <code title={result.target}>{shortenTargetRef(result.target)}</code>
          <span className="last-analysis-time">
            · {formatTimeSince(result.completedAt, now)}
          </span>
        </div>
      </div>
      <button
        className="secondary-button last-analysis-open"
        type="button"
        disabled={disabled}
        onClick={() => onOpen(result.runId)}
      >
        Open results
        <Icon name="arrowRight" />
      </button>
    </section>
  );
}
