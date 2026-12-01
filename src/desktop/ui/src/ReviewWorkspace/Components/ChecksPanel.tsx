import type { OverviewChecks } from "../Models/OverviewChecks";
import { LimitationList } from "./LimitationList";
import { OmissionList } from "./OmissionList";
import { ValidationRemovalList } from "./ValidationRemovalList";

export interface ChecksPanelProps {
  readonly checks: OverviewChecks;
}

export function ChecksPanel({ checks }: ChecksPanelProps) {
  const { removals } = checks;

  return (
    <section
      className="overview-checks"
      aria-labelledby="overview-checks-heading"
    >
      <h3 id="overview-checks-heading">What was and wasn&apos;t checked</h3>
      <details className="check-disclosure check-summary">
        <summary>{checks.summary}</summary>
        <ul className="check-list">
          {checks.checkerNotRun ? (
            <li>
              Claims cite the code they describe but weren&apos;t independently
              checked.
            </li>
          ) : null}
          {checks.buildAndTestsNotRun ? (
            <li>Build and tests were not run</li>
          ) : null}
          <li>{checks.reviewState}</li>
          {checks.notes.map((note) => (
            <li key={note.key}>{note.value}</li>
          ))}
          <li className="unknown-label">
            Tests and symbols: <em>Unknown — not analyzed</em>
          </li>
        </ul>
        {checks.limitations.length > 0 ? (
          <details className="check-disclosure">
            <summary>Limitations ({checks.limitations.length})</summary>
            <LimitationList limitations={checks.limitations} />
          </details>
        ) : null}
        {checks.omissions.length > 0 ? (
          <details className="check-disclosure">
            <summary>Omission summaries ({checks.omissions.length})</summary>
            <OmissionList omissions={checks.omissions} />
          </details>
        ) : null}
        {removals === null ? null : removals.items.length === 0 ? (
          <p className="check-note">{removals.summary}</p>
        ) : (
          <details className="check-disclosure">
            <summary>{removals.summary}</summary>
            <ValidationRemovalList removals={removals.items} />
          </details>
        )}
      </details>
    </section>
  );
}
