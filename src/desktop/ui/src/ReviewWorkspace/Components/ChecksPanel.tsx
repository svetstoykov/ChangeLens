import type { OverviewChecks } from "../Models/OverviewChecks";
import type { OverviewStructural } from "../Models/OverviewStructural";
import { LimitationList } from "./LimitationList";
import { OmissionList } from "./OmissionList";
import { ValidationRemovalList } from "./ValidationRemovalList";

export interface ChecksPanelProps {
  readonly checks: OverviewChecks;
}

function StructuralCheckItems({
  structural,
}: {
  readonly structural: OverviewStructural;
}) {
  if (structural.status === "notAnalyzed") {
    return (
      <li className="unknown-label">
        Structural evidence: <em>Unknown — not analyzed</em>
      </li>
    );
  }
  if (structural.status === "noSupportedLanguages") {
    return (
      <li className="unknown-label">
        Language not supported for symbol or test extraction
      </li>
    );
  }
  return (
    <>
      <li>
        Manifests, changed symbols, and static test links were checked on the
        frozen snapshot.
      </li>
      <li>
        {structural.relatedTestCaseCount > 0
          ? `${structural.relatedTestCaseCount} related ${
              structural.relatedTestCaseCount === 1 ? "test" : "tests"
            } linked across ${structural.relatedTestFileCount} ${
              structural.relatedTestFileCount === 1 ? "file" : "files"
            } (static links only; tests were not run).`
          : "No directly linked tests found (static analysis only; indirect or runtime tests may exist, and tests were not run)."}
      </li>
      {structural.status === "partialLanguages" &&
      structural.unsupportedChangedFileCount > 0 ? (
        <li className="unknown-label">
          {structural.unsupportedChangedFileCount} changed{" "}
          {structural.unsupportedChangedFileCount === 1
            ? "file uses"
            : "files use"}{" "}
          languages not supported for symbol or test extraction.
        </li>
      ) : null}
      {structural.relatedTestsTruncated ? (
        <li className="unknown-label">
          The run&apos;s linked-test list is truncated; some linked test files
          may be missing.
        </li>
      ) : null}
    </>
  );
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
          <StructuralCheckItems structural={checks.structural} />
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
