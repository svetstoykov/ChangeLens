import { findingSeverityOrder } from "../Constants/findingConstants";
import type { OverviewOutcome } from "../Models/OverviewOutcome";
import type { SeverityCounts } from "../Models/SeverityCounts";
import type { TriageFinding } from "../Models/TriageFinding";
import { describeSeverityCount } from "../Services/describeSeveritySummary";
import { pluralize } from "../Services/pluralize";
import { FindingsTriage } from "./FindingsTriage";

export interface OutcomePanelProps {
  readonly outcome: OverviewOutcome;
  readonly severityCounts: SeverityCounts | null;
  readonly triage: readonly TriageFinding[];
  readonly changedFileCount: number | null;
  readonly limitationStepCount: number | null;
  readonly onOpenFinding: (finding: TriageFinding) => void;
}

export function OutcomePanel({
  outcome,
  severityCounts,
  triage,
  changedFileCount,
  limitationStepCount,
  onOpenFinding,
}: OutcomePanelProps) {
  const summaryParts: string[] = [];
  if (severityCounts !== null) {
    for (const severity of findingSeverityOrder) {
      if (severityCounts[severity] > 0) {
        summaryParts.push(
          describeSeverityCount(severity, severityCounts[severity]),
        );
      }
    }
  }
  if (changedFileCount !== null) {
    summaryParts.push(
      `${changedFileCount} ${pluralize(changedFileCount, "file", "files")}`,
    );
  }

  return (
    <section className="overview-outcome" aria-labelledby="review-heading">
      <header className="outcome-header">
        <div className="outcome-title-group">
          <span className="eyebrow">Review outcome</span>
          {outcome.kind === "available" ? (
            <h2
              id="review-heading"
              tabIndex={-1}
              className="outcome-headline"
              data-recommendation={outcome.recommendation}
            >
              {outcome.headline}
            </h2>
          ) : (
            <h2
              id="review-heading"
              tabIndex={-1}
              className="outcome-headline"
              data-recommendation="unavailable"
            >
              Review unavailable
            </h2>
          )}
        </div>
        {summaryParts.length > 0 ? (
          <p className="outcome-summary-counts tabular-nums">
            {summaryParts.join(" · ")}
          </p>
        ) : null}
      </header>

      {outcome.kind === "available" ? (
        <>
          {outcome.showCleanReviewCaveat ? (
            <p className="outcome-note">
              A clean review isn&apos;t proof that there are no defects.
            </p>
          ) : null}
          {outcome.withheldNote === null ? null : (
            <p className="outcome-note">{outcome.withheldNote}</p>
          )}
          {limitationStepCount !== null && limitationStepCount > 0 ? (
            <p className="outcome-limitation-note tabular-nums">
              {limitationStepCount}{" "}
              {pluralize(
                limitationStepCount,
                "analysis step",
                "analysis steps",
              )}{" "}
              finished with limitations — see Scope &amp; limitations.
            </p>
          ) : null}
          {severityCounts === null ? null : (
            <FindingsTriage
              counts={severityCounts}
              findings={triage}
              onOpenFinding={onOpenFinding}
            />
          )}
        </>
      ) : (
        <p className="outcome-note">{outcome.reason}</p>
      )}
    </section>
  );
}
