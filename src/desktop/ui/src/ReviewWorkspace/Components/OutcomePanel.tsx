import type { OverviewOutcome } from "../Models/OverviewOutcome";
import type { SeverityCounts } from "../Models/SeverityCounts";
import type { TriageFinding } from "../Models/TriageFinding";
import { FindingsTriage } from "./FindingsTriage";

export interface OutcomePanelProps {
  readonly outcome: OverviewOutcome;
  readonly severityCounts: SeverityCounts | null;
  readonly triage: readonly TriageFinding[];
  readonly onOpenFinding: (finding: TriageFinding) => void;
}

export function OutcomePanel({
  outcome,
  severityCounts,
  triage,
  onOpenFinding,
}: OutcomePanelProps) {
  return (
    <section
      className="overview-outcome"
      aria-labelledby="overview-outcome-heading"
    >
      <h3 id="overview-outcome-heading">Review outcome</h3>
      {outcome.kind === "available" ? (
        <>
          <p
            className="outcome-headline"
            data-recommendation={outcome.recommendation}
          >
            {outcome.headline}
          </p>
          {outcome.showCleanReviewCaveat ? (
            <p className="outcome-note">
              A clean review isn&apos;t proof that there are no defects.
            </p>
          ) : null}
          {outcome.withheldNote === null ? null : (
            <p className="outcome-note">{outcome.withheldNote}</p>
          )}
          {severityCounts === null ? null : (
            <FindingsTriage
              counts={severityCounts}
              findings={triage}
              onOpenFinding={onOpenFinding}
            />
          )}
        </>
      ) : (
        <>
          <p className="outcome-headline" data-recommendation="unavailable">
            Findings unavailable
          </p>
          <p className="outcome-note">{outcome.reason}</p>
        </>
      )}
    </section>
  );
}
