import type { ActionError } from "../../Actions/Models/ActionError";
import type { OverviewChangedFile } from "../Models/OverviewChangedFile";
import type { OverviewCoverage } from "../Models/OverviewCoverage";
import type { OverviewStructural } from "../Models/OverviewStructural";
import {
  describeStructuralCoverage,
  describeTruncatedTests,
  describeUnsupportedLanguages,
} from "../Services/projectStructuralSummary";
import { pluralize } from "../Services/pluralize";
import { ChangedFilesCoverageList } from "./ChangedFilesCoverageList";
import { CoverageFileList } from "./CoverageFileList";

export interface CoverageSummaryProps {
  readonly coverage: OverviewCoverage;
  readonly structural: OverviewStructural;
  readonly loadError: ActionError | null;
  readonly onOpenChangedFile?: (file: OverviewChangedFile) => void;
}

function structuralTone(
  structural: OverviewStructural,
): "verified" | "unknown" {
  return structural.status === "analyzed" ||
    structural.status === "partialLanguages"
    ? "verified"
    : "unknown";
}

export function CoverageSummary({
  coverage,
  structural,
  loadError,
  onOpenChangedFile,
}: CoverageSummaryProps) {
  const { explained, changed, unexplained, files } = coverage;
  const unexplainedCount =
    unexplained?.reduce((total, group) => total + group.files.length, 0) ?? 0;
  const heading =
    changed === null
      ? `${explained} changed ${pluralize(explained, "file", "files")} explained by an area`
      : `${explained} of ${changed} changed ${pluralize(changed, "file", "files")} explained by an area`;

  return (
    <div className="overview-coverage">
      <p className="overview-structural" data-tone={structuralTone(structural)}>
        {describeStructuralCoverage(structural)}
      </p>
      {describeUnsupportedLanguages(structural) === null ? null : (
        <p className="overview-structural" data-tone="unknown">
          {describeUnsupportedLanguages(structural)}
        </p>
      )}
      {describeTruncatedTests(structural) === null ? null : (
        <p className="overview-structural" data-tone="unknown">
          {describeTruncatedTests(structural)}
        </p>
      )}
      {unexplained !== null && unexplained.length > 0 ? (
        <details className="check-disclosure">
          <summary>
            {heading} · {unexplainedCount} not explained
          </summary>
          <CoverageFileList groups={unexplained} />
        </details>
      ) : (
        <p>{heading}</p>
      )}
      {files !== null && files.length > 0 && onOpenChangedFile !== undefined ? (
        <details className="check-disclosure">
          <summary>Changed files ({files.length})</summary>
          <ChangedFilesCoverageList
            files={files}
            onOpenChangedFile={onOpenChangedFile}
          />
        </details>
      ) : null}
      {loadError === null ? null : (
        <p className="check-note">
          The list of changed files could not be loaded.
        </p>
      )}
    </div>
  );
}
